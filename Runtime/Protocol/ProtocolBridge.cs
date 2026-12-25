using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace KruChaang.Games
{
    public sealed class ProtocolBridge
    {
        public const double LaunchWaitSeconds = 5.0;
        public const double TokenTimeoutSeconds = 10.0;
        public const double PurchaseTimeoutSeconds = 300.0;

        private enum State
        {
            Idle,
            WaitingForLaunch,
            Hosted,
            Standalone
        }

        private sealed class Pending
        {
            public string ExpectedType;
            public double Deadline;
            public Action<Envelope> Complete;
            public Action<HostBridgeException> Fail;
        }

        private readonly IHostTransport transport;
        private readonly string[] extraOrigins;
        private readonly Action<string> log;
        private readonly Dictionary<string, Pending> pending = new Dictionary<string, Pending>();
        private State state = State.Idle;
        private HostFragment fragment;
        private double now;
        private double launchDeadline;
        private int nextRequestId = 1;

        public event Action<HostStartResult> Resolved;
        public event Action Paused;
        public event Action Resumed;
        public event Action BackRequested;

        public HostStartResult Result { get; private set; }
        public LaunchInfo Launch => Result?.Launch;
        public HostMode Mode => Result?.Mode ?? HostMode.Standalone;
        public bool IsHosted => Result != null && Result.IsHosted;
        public string HostOrigin { get; private set; }
        public IHostTransport Transport => transport;
        internal string NavigateExitUrl => fragment?.ExitUrl;

        public ProtocolBridge(IHostTransport transport, IEnumerable<string> extraHostOrigins = null, Action<string> log = null)
        {
            this.transport = transport ?? throw new ArgumentNullException(nameof(transport));
            extraOrigins = extraHostOrigins == null ? new string[0] : new List<string>(extraHostOrigins).ToArray();
            this.log = log;
            this.transport.Received += Receive;
        }

        public void Start(HostFragment hostFragment, double nowSeconds)
        {
            if (state != State.Idle)
            {
                return;
            }

            now = nowSeconds;
            fragment = hostFragment ?? HostFragment.Parse(null, null);
            switch (fragment.Mode)
            {
                case HostMode.Navigate:
                    Resolve(new HostStartResult(HostMode.Navigate, LaunchInfo.FromNavigate(fragment)), State.Hosted);
                    break;
                case HostMode.Bridge:
                    state = State.WaitingForLaunch;
                    launchDeadline = now + LaunchWaitSeconds;
                    SendReady();
                    break;
                default:
                    Resolve(new HostStartResult(HostMode.Standalone, null), State.Standalone);
                    break;
            }
        }

        public void Tick(double nowSeconds)
        {
            now = nowSeconds;
            if (state == State.WaitingForLaunch && now >= launchDeadline)
            {
                Resolve(new HostStartResult(HostMode.Standalone, null), State.Standalone);
            }

            if (pending.Count == 0)
            {
                return;
            }

            List<string> expired = null;
            foreach (var entry in pending)
            {
                if (now >= entry.Value.Deadline)
                {
                    if (expired == null)
                    {
                        expired = new List<string>();
                    }

                    expired.Add(entry.Key);
                }
            }

            if (expired == null)
            {
                return;
            }

            foreach (var id in expired)
            {
                var request = pending[id];
                pending.Remove(id);
                request.Fail(new HostBridgeException("timeout", "The host did not answer in time."));
            }
        }

        public Task<string> RequestTokenAsync()
        {
            var source = new TaskCompletionSource<string>();
            if (!IsBridgeHosted)
            {
                source.SetException(new HostBridgeException("not-hosted", "Token refresh needs a bridge-hosted game."));
                return source.Task;
            }

            Register(MessageTypes.AuthRefresh, null, MessageTypes.AuthToken, TokenTimeoutSeconds,
                envelope =>
                {
                    var token = envelope.Payload["token"] as JValue;
                    if (token == null || token.Type != JTokenType.String || string.IsNullOrEmpty((string)token))
                    {
                        source.TrySetException(new HostBridgeException("protocol", "The auth.token reply has no token."));
                        return;
                    }

                    source.TrySetResult((string)token);
                },
                exception => source.TrySetException(exception));
            return source.Task;
        }

        public Task<PurchaseResult> RequestPurchaseAsync(string productId)
        {
            var source = new TaskCompletionSource<PurchaseResult>();
            if (!IsBridgeHosted)
            {
                source.SetResult(PurchaseResult.NotAvailable);
                return source.Task;
            }

            var payload = new JObject { ["productId"] = productId ?? string.Empty };
            Register(MessageTypes.PurchaseRequest, payload, MessageTypes.PurchaseResult, PurchaseTimeoutSeconds,
                envelope =>
                {
                    var raw = (envelope.Payload["result"] as JValue)?.Value as string;
                    source.TrySetResult(PurchaseResultWire.Parse(raw));
                },
                _ => source.TrySetResult(PurchaseResult.Failed));
            return source.Task;
        }

        public bool RequestSignIn()
        {
            if (!IsBridgeHosted)
            {
                return false;
            }

            SendEnvelope(MessageTypes.SignInRequest, null, new JObject());
            return true;
        }

        public bool Exit(string reason)
        {
            switch (Mode)
            {
                case HostMode.Bridge when IsHosted:
                    var payload = new JObject();
                    if (!string.IsNullOrEmpty(reason))
                    {
                        payload["reason"] = reason;
                    }

                    SendEnvelope(MessageTypes.Exit, null, payload);
                    return true;
                case HostMode.Navigate when IsHosted:
                    transport.Navigate(fragment.ExitUrl);
                    return true;
                default:
                    return false;
            }
        }

        public void Receive(InboundMessage message)
        {
            if (message == null || (state != State.WaitingForLaunch && state != State.Hosted) || fragment.Mode == HostMode.Navigate)
            {
                return;
            }

            if (message.Channel != transport.Channel || transport.Channel == HostChannel.None)
            {
                return;
            }

            if (transport.Channel == HostChannel.Window)
            {
                if (!message.FromParent)
                {
                    return;
                }

                var allowed = state == State.Hosted
                    ? string.Equals(message.Origin, HostOrigin, StringComparison.Ordinal)
                    : HostOrigins.IsAllowed(message.Origin, extraOrigins);
                if (!allowed)
                {
                    return;
                }
            }

            var envelope = ProtocolCodec.Parse(message.Data);
            if (envelope == null)
            {
                return;
            }

            Log($"host> {envelope.Type}{IdSuffix(envelope.Id)}");
            if (envelope.Version != ProtocolCodec.Version)
            {
                ReplyError(envelope, "unsupported-version", "Only protocol version 1 is supported.", message.Origin);
                return;
            }

            switch (envelope.Type)
            {
                case MessageTypes.Launch:
                    OnLaunch(envelope, message);
                    break;
                case MessageTypes.Pause:
                    if (state == State.Hosted)
                    {
                        Paused?.Invoke();
                    }

                    break;
                case MessageTypes.Resume:
                    if (state == State.Hosted)
                    {
                        Resumed?.Invoke();
                    }

                    break;
                case MessageTypes.Back:
                    OnBack();
                    break;
                case MessageTypes.AuthToken:
                case MessageTypes.PurchaseResult:
                case MessageTypes.Error:
                    OnReply(envelope);
                    break;
                default:
                    ReplyError(envelope, "unknown-type", $"Unknown message type {envelope.Type}.", message.Origin);
                    break;
            }
        }

        private bool IsBridgeHosted => state == State.Hosted && Mode == HostMode.Bridge;

        private void OnLaunch(Envelope envelope, InboundMessage message)
        {
            if (state != State.WaitingForLaunch)
            {
                return;
            }

            if (!LaunchInfo.TryParse(envelope.Payload, out var launch))
            {
                Log("host> launch ignored: invalid payload");
                return;
            }

            HostOrigin = transport.Channel == HostChannel.Window ? message.Origin : null;
            Resolve(new HostStartResult(HostMode.Bridge, launch), State.Hosted);
        }

        private void OnBack()
        {
            if (state != State.Hosted)
            {
                return;
            }

            var handler = BackRequested;
            if (handler == null)
            {
                Exit("back");
                return;
            }

            handler();
        }

        private void OnReply(Envelope envelope)
        {
            if (state != State.Hosted)
            {
                return;
            }

            if (envelope.Type == MessageTypes.Error)
            {
                var replyTo = (envelope.Payload["replyTo"] as JValue)?.Value as string;
                if (replyTo == null || !pending.TryGetValue(replyTo, out var failed))
                {
                    return;
                }

                pending.Remove(replyTo);
                var code = (envelope.Payload["code"] as JValue)?.Value as string ?? "error";
                var text = (envelope.Payload["message"] as JValue)?.Value as string ?? "The host reported an error.";
                failed.Fail(new HostBridgeException(code, text));
                return;
            }

            if (envelope.Id == null || !pending.TryGetValue(envelope.Id, out var request))
            {
                return;
            }

            pending.Remove(envelope.Id);
            if (request.ExpectedType != envelope.Type)
            {
                request.Fail(new HostBridgeException("protocol", $"Expected {request.ExpectedType} but got {envelope.Type}."));
                return;
            }

            request.Complete(envelope);
        }

        private void Resolve(HostStartResult result, State newState)
        {
            if (Result != null)
            {
                return;
            }

            Result = result;
            state = newState;
            Resolved?.Invoke(result);
        }

        private void SendReady()
        {
            var json = ProtocolCodec.Serialize(MessageTypes.Ready, null, new JObject { ["protocol"] = SdkInfo.Protocol });
            switch (transport.Channel)
            {
                case HostChannel.Window:
                    Log($"host< {MessageTypes.Ready}");
                    foreach (var origin in HostOrigins.Default)
                    {
                        transport.Send(json, origin);
                    }

                    foreach (var origin in extraOrigins)
                    {
                        if (!string.IsNullOrEmpty(origin))
                        {
                            transport.Send(json, origin);
                        }
                    }

                    break;
                case HostChannel.ChangHost:
                    Log($"host< {MessageTypes.Ready}");
                    transport.Send(json, null);
                    break;
            }
        }

        private void Register(string type, JObject payload, string expectedType, double timeout,
            Action<Envelope> complete, Action<HostBridgeException> fail)
        {
            var id = $"g{nextRequestId++}";
            pending[id] = new Pending
            {
                ExpectedType = expectedType,
                Deadline = now + timeout,
                Complete = complete,
                Fail = fail
            };
            SendEnvelope(type, id, payload);
        }

        private void SendEnvelope(string type, string id, JObject payload)
        {
            Log($"host< {type}{IdSuffix(id)}");
            var json = ProtocolCodec.Serialize(type, id, payload);
            transport.Send(json, transport.Channel == HostChannel.Window ? HostOrigin : null);
        }

        private void ReplyError(Envelope request, string code, string text, string origin)
        {
            if (request.Id == null)
            {
                return;
            }

            var payload = new JObject { ["code"] = code, ["message"] = text, ["replyTo"] = request.Id };
            Log($"host< {MessageTypes.Error} replyTo={request.Id}");
            var json = ProtocolCodec.Serialize(MessageTypes.Error, null, payload);
            var target = transport.Channel == HostChannel.Window ? (state == State.Hosted ? HostOrigin : origin) : null;
            transport.Send(json, target);
        }

        private void Log(string line)
        {
            log?.Invoke(line);
        }

        private static string IdSuffix(string id)
        {
            return id == null ? string.Empty : $" id={id}";
        }
    }
}
