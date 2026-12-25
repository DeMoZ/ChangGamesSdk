using System;
using System.Runtime.InteropServices;
using KruChaang.Games;
using Newtonsoft.Json;
using UnityEngine;

public class BridgeSmoke : MonoBehaviour
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void KcSmoke_Report(string text);
#endif

    private HostBridge bridge;
    private PlayerSession session;
    private BackendClient backendClient;
    private ContentClient contentClient;
    private bool paused;
    private bool confirmExit;
    private int tokenLength;
    private string note = string.Empty;
    private string lastReport;
    private string parsedPlayerId;
    private string sessionStateText = "Pending";
    private int smokeLearningMark;

    private async void Start()
    {
        var options = new HostBridgeOptions { LogTraffic = Debug.isDebugBuild };
        if (Debug.isDebugBuild)
        {
            options.ExtraHostOrigins.Add("http://localhost:8001");
        }

        var parsed = JsonConvert.DeserializeObject<BackendPlayer>("{\"playerId\":\"smoke-player-7\",\"env\":\"dev\",\"signInProvider\":\"guest\"}");
        parsedPlayerId = parsed == null ? "parse failed" : parsed.PlayerId;
        smokeLearningMark = LearningRules.UpdateMark(LearningQuestionKind.SelectWord, 2, 1, false, true).Mark;

        bridge = HostBridge.Create(options);
        bridge.Paused += OnPaused;
        bridge.Resumed += OnResumed;
        bridge.BackRequested += OnBack;

        try
        {
            session = await PlayerSession.CreateAsync(bridge, new PlayerSessionOptions
            {
                GameId = "smoke",
                EditorEnvironment = GameEnvironment.Dev
            });
            backendClient = session.Backend;
            contentClient = session.Content;
            sessionStateText = session.State.ToString();
        }
        catch (Exception)
        {
            var env = GameEnvironment.Dev;
            backendClient = new BackendClient(EnvironmentTable.ApiUrl(env), new UnityWebRequestTransport(), new HostTokenSource(bridge.Protocol));
            contentClient = new ContentClient(EnvironmentTable.ContentUrl(env));
            sessionStateText = SessionState.NeedsSignIn.ToString();
        }
    }

    private void OnPaused()
    {
        paused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    private void OnResumed()
    {
        paused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    private void OnBack()
    {
        confirmExit = true;
    }

    private async void RefreshToken()
    {
        try
        {
            var token = await bridge.RequestTokenAsync();
            tokenLength = token.Length;
            note = "Token refreshed";
        }
        catch (Exception exception)
        {
            note = $"Refresh failed: {exception.Message}";
        }
    }

    private async void TestPurchase()
    {
        try
        {
            if (session != null)
            {
                var outcome = await session.PurchaseAsync("smoke.product");
                note = $"Purchase: {outcome.Result} owned={outcome.IsOwned}";
            }
            else
            {
                var result = await bridge.RequestPurchaseAsync("smoke.product");
                note = $"Purchase: {result}";
            }
        }
        catch (Exception exception)
        {
            note = $"Purchase failed: {exception.Message}";
        }
    }

    private string StateText()
    {
        if (!bridge.Started.IsCompleted)
        {
            return "Waiting for host";
        }

        var result = bridge.Started.Result;
        if (!result.IsHosted)
        {
            return "Standalone";
        }

        var via = result.Mode == HostMode.Navigate ? "navigate" : "bridge";
        return $"Hosted {EnvironmentTable.ToWireName(result.Launch.Environment)} via {via}";
    }

    private void OnGUI()
    {
        var scale = Mathf.Max(1f, Screen.height / 480f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        var state = StateText();
        var launch = bridge.Launch;
        var length = launch != null && tokenLength == 0 ? launch.Token.Length : tokenLength;
        var clientsReady = backendClient != null && contentClient != null;
        var report = $"{state} | paused={paused} | platform={(launch == null ? "-" : launch.Platform)} | token={length} | player={parsedPlayerId} | session={sessionStateText} | mark={smokeLearningMark} | clients={clientsReady} | {note}";
        if (report != lastReport)
        {
            lastReport = report;
            Report(report);
        }

        GUILayout.BeginArea(new Rect(10, 10, 440, 460));
        GUILayout.Label($"State: {state}");
        GUILayout.Label($"Session: {sessionStateText}");
        GUILayout.Label($"Environment: {(launch == null ? "-" : EnvironmentTable.ToWireName(launch.Environment))}");
        GUILayout.Label($"Platform: {(launch == null ? "-" : launch.Platform)}");
        GUILayout.Label($"Paused: {paused}");
        GUILayout.Label($"Token length: {length}");
        GUILayout.Label($"Parsed player id: {parsedPlayerId}");
        GUILayout.Label($"Learning mark: {smokeLearningMark}");
        GUILayout.Label(note);
        if (GUILayout.Button("Refresh token"))
        {
            RefreshToken();
        }

        if (GUILayout.Button("Purchase"))
        {
            TestPurchase();
        }

        if (GUILayout.Button("Exit"))
        {
            note = bridge.Exit("player") ? "Exit sent" : "No host";
        }

        if (confirmExit)
        {
            GUILayout.Label("Exit the game?");
            if (GUILayout.Button("Exit"))
            {
                confirmExit = false;
                bridge.Exit("back");
            }

            if (GUILayout.Button("Stay"))
            {
                confirmExit = false;
            }
        }

        GUILayout.EndArea();
    }

    private static void Report(string text)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        KcSmoke_Report(text);
#endif
    }
}
