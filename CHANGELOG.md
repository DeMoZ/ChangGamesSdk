# Changelog

## 1.0.0

### Added

- Full `BackendClient` (`PostChangedLogsAsync`, `GetSaveAsync`, `PutSaveAsync`, `GetEntitlementsAsync`, retries with `Retry-After` / exponential backoff via `IRealtimeDelay` / `UnityRealtimeDelay`, and 401 refresh-once handling) matched against `DeMoZ/KruChaangPlatform` `contracts-v1.1.0`; `ImmediateDelay` in `Testing/`.
- `PlayerSession`, `PlayerSessionOptions`, `JwtExpiry`, `IStandaloneAuth` / `UnityStandaloneAuth` (`com.unity.services.authentication` `3.6.0`), `IGoogleIdTokenSource` / `WebGLGoogleIdTokenSource`, `Runtime/Plugins/WebGL/KruChaangGoogleSignIn.jslib`, `WebGLTemplates~/google-auth/index.html`, and `FakeStandaloneAuth` / `FakeGoogleIdTokenSource` in `Testing/`.
- `ContentClient`, `ContentManifest`, `ContentBase` (and models with `SentenceWordModifiers`), `MediaPath`, `IAudioClipLoader` / `UnityAudioClipLoader` matched against `DeMoZ/KruChaangPlatform` `contracts/content-base.schema.json` at `contracts-v1.0.0`.
- `LearningRules` (`UpdateMark`, `AppendAnswer`, `GetHiddenWordIndices`, `CheckSentence`, `NormalizeUtcTime`), models (`LearningQuestionKind`, `MarkUpdateResult`, `SentenceCheckWord`, `SentenceCheckResult`), `Tools~/fetch-vectors.sh`, and pinned vector suite from `DeMoZ/KruChaangPlatform` tag `vectors-v1.0.0`.
- Protocol 1 purchase and sign-in requests (`PurchaseResult`, `PurchaseOutcome`, `ProtocolBridge.RequestPurchaseAsync` / `RequestSignIn`, `HostBridge` forwarding, `PlayerSession.PurchaseAsync` with entitlements confirmation, and `PlayerSession.RequestSignIn`).
- v1 testing fakes in `KruChaang.Games.Sdk.Testing` (`FakeHost` with `Install()` runner, `FakeBackend`, `FakeStandaloneAuth`, `FakeGoogleIdTokenSource`, `ImmediateDelay`).
- CI `webgl-build` job in `.github/workflows/ci.yml` building the `BridgeSmoke` WebGL scene with High managed stripping.

### Changed

- Package version bumped from `1.0.0-spike` to `1.0.0`; `com.unity.ugui` dependency dropped; `com.unity.services.authentication` (`3.6.0`), `com.unity.modules.audio` (`1.0.0`), and `com.unity.modules.unitywebrequestaudio` (`1.0.0`) added.
- `BridgeSmoke` extended to exercise `PlayerSession`, `BackendClient`, `ContentClient`, `LearningRules`, and `PurchaseAsync`.

### Removed

- Removed the v0 contract (`IMinigame`, `IGameHost`, `IPlayerContext`, `IGameSave`, `GameSaveSlot`, `IQuestionService`, `IQuestionSession`, `QuestionPreset`, `QuestionAvailability`, `AnswerResult`, `IEntitlements`, `ProductInfo`, `PurchaseResult`, `IGameLocalization`, `IGameAudio`, `IGameTheme`, `MinigameDefinition`, and the v0 fakes in `Testing/`). `LocalizationTable` stays.

## 1.0.0-spike

- Host bridge (`HostBridge`, `ProtocolBridge`, `HostFragment`, `HostOrigins`, `LaunchInfo`, `SafeArea`, `EnvironmentTable`): protocol 1 over `window.parent.postMessage` (with exact origin allowlist) and Android WebView `changHost` transports, plus navigate mode (`#host=chang&v=1&token=...&env=...`) with immediate fragment clearing, `ready`/`launch` handshake, `auth.refresh`/`auth.token` request matching, `pause`/`resume`, `back`, and `exit`.
- `HostTokenSource` and `IAccessTokenSource`: supplies the host launch token and refreshes it via `auth.refresh`.
- Minimal `BackendClient` (`GetMeAsync`, `GetProgressAsync`) over `IHttpTransport` / `UnityWebRequestTransport`, with `BackendPlayer`, `ProgressLogs`, `ProgressLog`, `LogAnswer`, and `BackendException`; API field names verified against `DeMoZ/KruChaangPlatform` `docs/API.md` and tag `contracts-v1.0.0`.
- GitHub Actions CI (`.github/workflows/ci.yml`) with `meta-check` (`Tools~/check-metas.sh`) and `editmode-tests` on `.ci/HostProject` (Unity `6000.3.12f1`), plus the WebGL bridge smoke scene and local test pages.
- The v0 contract types (`IMinigame`, `IGameHost`, `FakeGameHost`, and related v0 interfaces and models) are still present in this spike package and are removed in `1.0.0`.

## 0.1.0

- Contract types: `IMinigame`, `IGameHost`, `IPlayerContext`, `IGameSave`, `IQuestionService`, `IQuestionSession`, `IEntitlements`, `IGameLocalization`, `IGameAudio`, `IGameTheme`, `MinigameDefinition` and their data types.
- `LocalizationTable`: reader for a game's localization CSV.
- Testing assembly with `FakeGameHost` and in-memory fakes of every service.
