# Design

Seeded from Part C of Chang change `web-minigames` (repo `DeMoZ/Chang`, `openspec/changes/web-minigames/design.md`); the contracts it follows are that design's D2 (identity), D3 (API v1), D4 (protocol 1), D5 (token handoff), D7 (content export) and D8 (vectors), and the specs `games-protocol`, `backend-identity`, `player-data-api`, `entitlements`, `learning-rules`, `games-content-export` that move to `DeMoZ/KruChaangPlatform`. "Chang design" below means that file.

## Context

- The package today is v0 (`0.1.0`, tag `v0.1.0`): `Runtime/` (contract types, `LocalizationTable`), `Testing/` (`FakeGameHost` and fakes, define-constrained), `Tests/Editor/` (NUnit). Dependency `com.unity.ugui`. No CI, no `.gitignore`.
- Myth Army builds against v0 today. Its spike (Chang task 2.3) needs the bridge before its own migration, so the spike tag keeps the v0 types.
- Chang (the reference for versions): Unity `6000.3.12f1`, `com.unity.nuget.newtonsoft-json` `3.2.2`, `com.unity.services.authentication` `3.6.0` (resolved), `com.unity.test-framework` `1.6.0`. Chang's WebGL Google sign-in is `Assets/Plugins/WebGL/ChangGoogleSignIn.jslib` + `WebGLTemplates/ChangPWA/google-auth/index.html` (OpenID Connect popup, `response_type=id_token`), and its log classes are `Scripts/Profile/VocabularyQuestLog.cs`, `SentenceQuestLog.cs`, `LogUnit.cs`.
- Unity WebGL has no threads: no `Task.Delay`, no timers on the thread pool; `UnityWebRequest` is the only HTTP; continuations run on the main thread.
- The package folder is consumed as an immutable git package: every imported file and folder needs a committed `.meta`; folders starting with `.` or ending with `~` are not imported.

## Goals / Non-Goals

**Goals:**
- The spike (§1–§6 of tasks.md) is small, ends in tag `v1.0.0-spike`, and is all Chang task 2.1 checks: HostBridge tests green in CI and the tag.
- Every rule of protocol handling lives in plain C# with no `UnityEngine` call, tested in EditMode with fakes; the `.jslib` files only move strings.
- `v1.0.0` covers everything Chang task 11.2 lists.

**Non-Goals:**
- The host side, the backend, Myth Army's question panel and screens.
- Payments; a standalone checkout; merging a standalone guest's progress into an existing Google player.
- Offline play and a local progress cache in the SDK (a game keeps its own if it needs one).
- Pictures from the content base (only sounds are needed by the first game; adding a texture loader later is additive).

## Decisions

### S1. Layout and assemblies

```
ChangGamesSdk/
  package.json                 1.0.0-spike → 1.0.0; deps newtonsoft-json 3.2.2 (spike), services.authentication 3.6.0 (§9)
  Runtime/                     KruChaang.Games.Sdk.asmdef, namespace KruChaang.Games
    SdkInfo.cs                 Major 1, Minor 0, Protocol 1
    LocalizationTable.cs       kept from v0
    Environment/               GameEnvironment (Dev, Staging, Production), EnvironmentTable
    Protocol/                  pure C#: Envelope, ProtocolCodec, MessageTypes, LaunchInfo, SafeArea, HostFragment,
                               HostOrigins, InboundMessage, IHostTransport, HostChannel, HostMode, ProtocolBridge,
                               HostBridgeException, PurchaseResult (§12)
    Hosting/                   HostBridge (MonoBehaviour facade), HostBridgeOptions, HostFragmentCapture,
                               WebGLHostTransport, NullHostTransport
    Backend/                   IHttpTransport, HttpRequest, HttpResponse, UnityWebRequestTransport, IAccessTokenSource,
                               IRealtimeDelay, UnityRealtimeDelay, BackendClient, BackendException, models
    Session/                   PlayerSession, PlayerSessionOptions, JwtExpiry, IStandaloneAuth, UnityStandaloneAuth,
                               IGoogleIdTokenSource, WebGLGoogleIdTokenSource (§9)
    Content/                   ContentClient, ContentManifest, ContentBase + models, MediaPath, IAudioClipLoader,
                               UnityAudioClipLoader (§10)
    Learning/                  LearningRules + models (§11)
    Plugins/WebGL/             KruChaangHostBridge.jslib, KruChaangGoogleSignIn.jslib (WebGL only)
  Testing/                     KruChaang.Games.Sdk.Testing.asmdef (UNITY_EDITOR || KRUCHAANG_GAMES_FAKE_HOST):
                               FakeHost, FakeBackend, FakeStandaloneAuth, FakeGoogleIdTokenSource, ImmediateDelay
  Tests/Editor/                KruChaang.Games.Sdk.Tests.asmdef; Protocol/, Backend/, Session/, Content/, Learning/
                               (+ LearningVectors/), Fakes/, Fixtures/, LocalizationTableTests.cs
  WebGLTemplates~/google-auth/index.html   copied by a game into its WebGL template (not imported)
  Tools~/                      check-metas.sh, fetch-vectors.sh (not imported)
  .ci/HostProject/             Unity project used by CI and local test runs (not imported)
  .ci/bridge-test/             local browser pages for the bridge check (not imported)
  .github/workflows/ci.yml
```

One runtime assembly: the pure parts are separate by folder and by having no `UnityEngine` calls, not by assembly, so a game references one assembly. Public types are flat in `KruChaang.Games` like v0. Alternative (a `noEngineReferences` core assembly) rejected: two assemblies for a game to reference with no gain the tests need.

### S2. JSON: Newtonsoft (`com.unity.nuget.newtonsoft-json`)

`JsonUtility` cannot read dictionaries (`translations {lang: text}` in `base.json`), cannot keep a raw JSON value (protocol `payload`, game save `data`) and cannot tell a missing field from a default. Newtonsoft is Unity's own package, already used by Chang and pulled in by Unity Authentication. Model classes and each of their properties get `[UnityEngine.Scripting.Preserve]` so IL2CPP stripping keeps the constructors and setters that only reflection uses (a class-level attribute keeps only the type and its default constructor; a `link.xml` inside a package is not read by Unity, so none is used); the smoke build runs with managed stripping level High and parses a fixed `BackendPlayer` JSON, and the WebGL build job (§14) repeats it.

### S3. Protocol layering: pure bridge, thin transport

- `IHostTransport`: `HostChannel Channel` (`None`, `Window`, `ChangHost`), `string Hostname`, `void Send(string json, string targetOrigin)`, `void Navigate(string url)`, `event Action<InboundMessage> Received`. `InboundMessage` = `Data` (JSON text), `Origin`, `FromParent`, `Channel`.
- `ProtocolBridge` (pure): `Start(HostFragment, double now)`, `Tick(double now)`, `Receive(InboundMessage)`; state `Detecting → WaitingForLaunch → Hosted | Standalone`; `Resolved` event with the mode and `LaunchInfo`; `Paused`, `Resumed`; `Task<string> RequestTokenAsync()`, `Task<PurchaseResult> RequestPurchaseAsync(string productId)`, `bool RequestSignIn()`, `bool Exit(string reason)`; a `log` callback that receives only types and ids. Time comes in as `now` (seconds of real time), so tests drive the 5 s, 10 s and 300 s limits without waiting.
- `HostBridge` (MonoBehaviour, hidden `DontDestroyOnLoad` object): `HostBridge.Create(HostBridgeOptions)` (one per page; a second call throws), `Task<HostStartResult> Started`, `Mode`, `Launch`, `Protocol` (the `ProtocolBridge`), events forwarded from the bridge; `Update` calls `Tick(Time.realtimeSinceStartupAsDouble)` (real time, so `timeScale = 0` does not stop the wait). `HostBridgeOptions`: `ExtraHostOrigins`, `Transport` (null = platform default), `LogTraffic`.
- `WebGLHostTransport` (`UNITY_WEBGL && !UNITY_EDITOR`): `DllImport("__Internal")` of the jslib and one static `[MonoPInvokeCallback]` that routes to the single instance (no GameObject name, no `SendMessage`). `NullHostTransport` elsewhere: channel `None`, empty fragment → standalone. `HostBridgeOptions.Transport` lets the Editor run against `FakeHost`.
- `KruChaangHostBridge.jslib` (functions prefixed `KcHost_`): `Init(callback)` returns the channel (`changHost` if `window.changHost` exists, else `Window` if `window.parent !== window`, else `None`) and attaches exactly one listener: `changHost.onmessage`, or `window` `message`; it passes `(data, origin, fromParent)` where `data` is the string, or `JSON.stringify` of an object (skipped if that throws), and `fromParent = event.source === window.parent`. `GetFragment()`, `ClearFragment()` (`history.replaceState(null, '', location.pathname + location.search)`), `GetHostname()`, `Send(json, targetOrigin)` (`changHost.postMessage(json)` as a string, or `window.parent.postMessage(JSON.parse(json), targetOrigin)` as an object), `Navigate(url)` (`location.assign`). Strings back to C# via `stringToNewUTF8` + `makeDynCall`, freed after the call, as in Chang's `ChangGoogleSignIn.jslib`.
- Alternatives: `SendMessage` to a named GameObject (couples the game's scene to a name, strings only) — rejected; origin checks in JS — rejected, they would be untested.

### S4. Origin rules and addressing `ready`

`HostOrigins.Default` = `https://kruchaang.win`, `https://www.kruchaang.win`, `https://staging.kruchaang.win`, `https://dev.kruchaang.win` (Chang design D4; Chang serves only https). Match is exact ordinal string equality on `scheme://host[:port]`, no suffix or case folding, plus `ExtraHostOrigins` (for `http://localhost:<port>` in a game's development build). The iframe has `referrerpolicy="no-referrer"`, so the game cannot learn the parent origin before `launch`: `ready` is posted once per allowed origin with that origin as the target; the browser delivers only the matching one. After `launch` the origin is locked: only it is accepted and addressed. `*` is never used. In the `ChangHost` channel there is no origin (AndroidX `addWebMessageListener` injects the object only into the game origin) and window messages are not listened to at all.

### S5. Hosting modes and the fragment

`HostFragmentCapture` runs at `RuntimeInitializeOnLoadMethod(BeforeSceneLoad)`: reads the fragment once, parses it with `HostFragment.Parse`, and when it holds a `token` clears it from the address at once, so the strip does not depend on when the game creates the bridge. Parsing (pure): split on `&`, `=`; percent-decode; `host=chang` and `v=1` required; without `token` → `Bridge`; with `token` and a known `env` → `Navigate`; with `token` and no known `env`, or anything else → `Standalone` (the token is still cleared). `return` is kept only if its origin passes `HostOrigins`; otherwise exit uses `EnvironmentTable.ChangUrl(env) + "#games"`. A navigate session sends no `ready` and has no request channel: `RequestTokenAsync` fails, purchase returns not available, exit and return-for-token navigate.

### S6. Envelope, replies, unknown input

- Outgoing: Newtonsoft writes `{"v":1,"type":…,"id":…,"payload":{…}}`, `id` omitted when null; request ids `g1`, `g2`, … per page session.
- Incoming: not a JSON object, or no string `type` → ignored. `v` ≠ 1 → not dispatched; with an `id` → `error {code:"unsupported-version", message, replyTo:id}`. Unknown type → ignored; with an `id` → `error {code:"unknown-type", …}` (the protocol spec: answer a request you cannot serve with an error naming its id).
- Replies: `auth.token` and `purchase.result` carry the request's `id` in the envelope; `error` carries `payload.replyTo`. Unknown id → ignored. Known id with the wrong reply type → the request fails (`HostBridgeException` code `protocol`). Pending requests are registered before `Send`, so a transport that answers synchronously works.
- Timeouts: `auth.refresh` 10 s; `purchase.request` 300 s (the player may be in a store dialog) → `Failed`.
- `launch` validity: non-empty `token`, `env` in `dev`/`staging`/`production`, absolute https `apiUrl` and `contentUrl`; other fields optional with defaults (`muted` false, `isGuest` false, `safeArea` zeros). Invalid → ignored (logged by type), the wait continues.
- Late or second `launch` → ignored. `pause` / `resume` / `back` / `error` before `launch` → ignored.
- `back` (host → game, no payload; Android system Back, Chang has no visible control over the game): raises `BackRequested`; the game shows its own exit control or confirmation, or calls `Exit`. With no subscriber the SDK sends `exit {reason:"back"}` at once, so the player does not wait for Chang's 2 s fallback. Chang closes the game itself when nothing answers within 2 s or Back is pressed again.

### S7. Environments

`EnvironmentTable`: `dev` → API `https://dev-api.kruchaang.win`, content `https://content.kruchaang.win/dev/`, Chang `https://dev.kruchaang.win/`; `staging` → `https://api.kruchaang.win`, `…/staging/`, `https://staging.kruchaang.win/`; `production` → `https://api.kruchaang.win`, `…/production/`, `https://kruchaang.win/` (Chang design D6 `AppEnvironment`). Standalone from the hostname: first label starts with `dev-` → `dev`; `localhost`, `127.0.0.1` → `dev`; otherwise `production` (games have only dev and production sites, Chang design "Architecture"). Hosted: the launch's own values win (Chang staging opens production game sites against staging data). Editor: `PlayerSessionOptions.EditorEnvironment`, default `dev`.

### S8. PlayerSession

- `PlayerSession.CreateAsync(HostBridge, PlayerSessionOptions)` after `HostBridge.Started`, and an overload over the pure `ProtocolBridge` and its start result that the tests use. The standalone hostname comes from the transport (`IHostTransport.Hostname`), overridable in the options. Options: `GameId`, `GoogleWebClientId` (the public client id of "KruChaang Web"), `EditorEnvironment`, and seams `HttpTransport`, `StandaloneAuth`, `GoogleIdTokenSource`, `Delay` (defaults: the Unity implementations).
- State `SignedIn | NeedsSignIn`, `IsHosted`, `IsGuest`, `Environment`, `ApiUrl`, `ContentUrl`, `UiLanguage`, `LearnLanguage`, `Backend` (a `BackendClient` with the session as `IAccessTokenSource`), `Content`, `Changed` event, `TokenExpiring` event (navigate), `ReturnForNewToken()`, `SignInWithGoogleAsync()`, `SignInAsGuestAsync()`, `ContinueWithGoogleAsync()`, `SignOut()`, `PurchaseAsync(productId)` → `PurchaseOutcome {Result, IsOwned}`, `RequestSignIn()`.
- Hosted token: `JwtExpiry.TryReadExp` decodes the JWT payload (base64url, no signature check: the backend verifies); missing or under 5 minutes → `auth.refresh` (bridge) or `TokenExpiring` (navigate). `GetTokenAsync(forceRefresh: true)` after a 401 refreshes once; a second 401 → `ReportUnauthorized` → the host token is dropped and the standalone path starts (`NeedsSignIn`).
- `ReturnForNewToken()`: navigate to the `return` URL with only its fragment replaced by `#game=<GameId>` (Chang passes `return` as a Chang page with `#games`; origin, path and any query stay as given, nothing is appended, no query is added). Plain exit uses `return` unchanged (Chang design D4 "Navigate mode and token expiry").
- Standalone (`UnityStandaloneAuth` over `com.unity.services.authentication`): `UnityServices.InitializeAsync(new InitializationOptions().SetEnvironmentName(env))`; cached session (`SessionTokenExists`) → `SignInAnonymouslyAsync()` restores that player; else `NeedsSignIn`. Google: `WebGLGoogleIdTokenSource` (port of Chang's popup jslib as `KruChaangGoogleSignIn.jslib`, functions `KcGoogle_`, redirect `<page folder>/google-auth/`) → `SignInWithGoogleAsync(idToken)`. Guest: `SignInAnonymouslyAsync()`. `IsGuest` = no linked external identity. Continue with Google for a guest: `LinkWithGoogleAsync`; on `AccountAlreadyLinked` → `SignOut(clearCredentials: true)` and `SignInWithGoogleAsync` (no merge). Forced refresh standalone: the SDK refreshes on its own; after a 401 the session signs in again from the cached session once. Editor: Google is not available (the jslib runs only in a WebGL player), guest works.
- The game's Unity project must be linked to Chang's Unity Cloud project (same project id) for the same player ids; that is Myth Army's owner step. The `google-auth/index.html` page ships in `WebGLTemplates~/google-auth/` (copied from Chang's template, no Chang branding) for the game to copy into its WebGL template.
- Alternative: a REST call to `external-token/google.com` instead of the Unity SDK (Chang design D2 offers both) — rejected for Unity games: the SDK keeps and refreshes the session for us.

### S9. Backend client

- Seam: `IHttpTransport.SendAsync(HttpRequest) → Task<HttpResponse>` (`Method`, `Url`, headers, body text; response `Status`, headers, body text; status 0 = network error). `UnityWebRequestTransport` completes a `TaskCompletionSource` from the request's `completed` callback; works in WebGL (browser fetch; CORS is the backend's).
- Spike (§4): `GetMeAsync()`, `GetProgressAsync(lang)`, bearer token from `IAccessTokenSource` (spike implementation `HostTokenSource` over the `ProtocolBridge`: the launch token, `auth.refresh` on a forced refresh; `PlayerSession` replaces it for games in §9), errors → `BackendException(Status, Code, Message)`, log line `GET /v1/me 200`.
- Full (§8): retries (3 after 429/5xx/0, `Retry-After` seconds or 1, 2, 4 s) through `IRealtimeDelay` (`UnityRealtimeDelay` awaits `Awaitable.NextFrameAsync()` until `Time.realtimeSinceStartupAsDouble` passes the deadline; tests use `ImmediateDelay`, which records the waits); 401 → `GetTokenAsync(true)` once → retry; second 401 → `ReportUnauthorized()` + `BackendException` with `IsUnauthorized`. `PostChangedLogsAsync(lang, words, sentences)`, `GetSaveAsync(gameId)` → `GameSave {Revision, DataJson}` (404 or empty → revision 0, null), `PutSaveAsync(gameId, baseRevision, dataJson)` → `SaveResult {Saved | Conflict, Revision, Current}`, `GetEntitlementsAsync()` → owned ids.
- Field names follow the platform's `docs/API.md` / `contracts/` at `contracts-v1.0.0`. Until those exist, the client uses camelCase names from Chang design D3: `/v1/me` `{playerId, env, signInProvider}`; progress `{words:[log], sentences:[log]}`, log `{key, mark, successSequence, utcTime, answers:[{utcTime, isCorrect}]}`; save `{revision, data}`; entitlements `{owned:[…]}`; error `{code, message}`. `data` is kept as raw JSON text (`JRaw`), never re-serialized.
- All fakes complete synchronously, so tests read `Task.Status` and `Result` without `async` test methods or threads.

### S10. Content client

`ContentClient(contentUrl, IHttpTransport, IAudioClipLoader)`: `GetManifestAsync()` → `{contentVersion, publishedAt}`; `GetBaseAsync()` → manifest, then `<version>/base.json`, cached per version; `LoadSoundAsync(mediaPath)` → `MediaPath.Validate` (non-empty, relative, no scheme, no `..`, no backslash) and `Uri.EscapeDataString` per segment → `UnityAudioClipLoader` (`UnityWebRequestMultimedia.GetAudioClip(url, AudioType.MPEG)`), clip cache per URL, `Release(mediaPath)` / `ReleaseAll()`. Models follow `contracts/content-base.schema.json` of `contracts-v1.0.0`; until it exists, the shape of Chang's export (Chang task 4.2): root `schema` (1), `contentVersion` (12 lowercase hex), `learnLanguage`, `books {vocabulary:[section], sentences:[section]}` with section `{key, name, lessons:[[itemKey]]}`, `words [{key, learnWord, phonetics, translations {langCode: text}, media}]`, `sentences [{key, translations {langCode: text with {0} placeholders}, words [{wordKey, displayIndex, modifiers}]}]`. `media` may be `{}` and holds only the parts that exist: `image` (path) and `sound`, `slow`, `syllables` (each `{female?, male?}` paths). `modifiers` is an int flag set `SentenceWordModifiers` (`MixFiller` 1, `Replaceable` 2, `Gender` 4). Language codes: th, en, ru, de, fr, zh-CN, zh-TW, ms, id, ko, ja, lo, vi. Media paths are relative to the version folder; keys and paths may contain spaces and underscores (escaped per segment). An unknown `schema` value fails `GetBaseAsync` with a clear error. Tests parse a hand-written fixture `Tests/Editor/Fixtures/base.sample.json` with one section, two words and one sentence.

### S11. Learning rules and vectors

- `LearningRules` (static, pure): mark and success-sequence update per question kind (`Demonstration`, `SelectWord`, `MatchWords`, `SentenceSelectWord`), hint and result; answer append with `LogLimit = 10`; hidden word indices of a sentence by mark; sentence check (placed vs expected) with the misplaced words. Exact signatures follow the vector schema of `vectors-v1.0.0`; the behaviour is ported from Chang (`VocabularyQuestLog.AddLog`, `ProjectConstants`, `PagesState`, and `SentenceAnswerChecker` on `origin/army-quiz-minigame`) and the vectors are the judge.
- Vectors come from the private platform repo `DeMoZ/KruChaangPlatform`, `vectors/` at tag `vectors-v1.0.0`. `Tools~/fetch-vectors.sh <tag>` downloads `mark-update.json`, `log-append.json`, `sentence-hidden-words.json`, `sentence-check.json` with `gh api` (the owner's GitHub login, run locally) into `Tests/Editor/LearningVectors/`, writes `VERSION.txt` with the tag, and creates a `.meta` with a fresh GUID for each new file. The files are committed, so CI needs no token for the private repo (same as Chang design D8 for Chang).
- Tests use NUnit `TestCaseSource` over the files read from `Path.GetFullPath("Packages/com.kruchaang.games.sdk/Tests/Editor/LearningVectors")`, one test per case named by its id.
- `writer-merge` and `guest-merge` are not part of the SDK (the backend and Chang merge; a game only posts changed logs), see Open questions.

### S12. Purchases and sign-in requests

`PurchaseResult` enum `Success`, `Cancelled`, `Failed`, `NotAvailable`, `SignInNeeded` maps `success`, `cancelled`, `failed`, `not-available`, `signin-needed`; unknown → `Failed`. `PlayerSession.PurchaseAsync` re-reads entitlements after `Success` (protocol spec "Purchase result values"). Standalone: `NotAvailable` until `games-purchases-web`. `RequestSignIn()` sends `signin.request` while bridge-hosted; Chang then closes the game. The v0 `PurchaseResult` type is deleted in §7 before this one is added, so the names do not clash.

### S13. Fakes

- `FakeHost`: implements `IHostTransport` (channel `Window`, origin `https://dev.kruchaang.win`, `FromParent` true) and the host side of protocol 1. Replies are queued and delivered by `Flush()`, like a browser's asynchronous `postMessage`; `FakeHost.Install()` adds a hidden runner that flushes every frame for Editor play mode. Settings: `Launch` (a `LaunchInfo` with a fake token whose `exp` is set), `Silent`, `NextToken`, `PurchaseResults[productId]`, `Backend` (optional `FakeBackend` to grant on success). Records: `ReceivedTypes`, `Exits`, `PurchaseRequests`, `SignInRequests`. `Pause()`, `Resume()`, `Send(rawJson)` for tests.
- `FakeBackend : IHttpTransport`: routes of S9, in-memory per token's player; `Grant`, `Revoke`, `FailNext(status, retryAfter)`; save revisions with 409; progress post replaces per key (the real writer merge is the backend's).
- `FakeStandaloneAuth`, `FakeGoogleIdTokenSource` (scripted token, cancel, already-linked), `ImmediateDelay`.
- Same define constraint as v0 (`UNITY_EDITOR || KRUCHAANG_GAMES_FAKE_HOST`).

### S14. CI

- Host project `.ci/HostProject/` (not imported because of the dot): `Packages/manifest.json` with `"com.kruchaang.games.sdk": "file:../../.."`, `com.unity.test-framework` `1.6.0`, `"testables": ["com.kruchaang.games.sdk"]`; `ProjectSettings/ProjectVersion.txt` `6000.3.12f1` (Chang's version; a `unityci/editor` image must exist for it, else the nearest `6000.3.x` with an image, recorded in the README). Same project for local runs.
- `.github/workflows/ci.yml` on `push` (all branches, tags `v*`) and `pull_request` into `main`: job `meta-check` (`bash "Tools~/check-metas.sh"`); job `editmode-tests` with `game-ci/unity-test-runner@v4` (`projectPath: .ci/HostProject`, `testMode: editmode`, `checkName: EditMode test results`, license secrets), `actions/cache@v4` for `.ci/HostProject/Library`, results uploaded with `actions/upload-artifact@v4`, a step failing when the results XML has `total="0"`, and a step failing when `git status --porcelain` shows a change outside `.ci/` (Unity writes missing metas into a `file:` package). §14 adds `webgl-build` with `game-ci/unity-builder@v4` (`targetPlatform: WebGL`) building `.ci/HostProject/Assets/BridgeSmoke/BridgeSmoke.unity`.
- Why a committed host project over game-ci's `packageMode`: a pinned editor version, the same project for local runs and for the WebGL smoke build, and direct control of `testables`; `packageMode` builds a throwaway project and cannot host the smoke scene.
- Secrets (owner): `UNITY_LICENSE` (contents of the Unity Personal license file), `UNITY_EMAIL`, `UNITY_PASSWORD`. The repo is public, so Actions minutes are free; pull requests from forks get no secrets and their test job fails, which is acceptable.

### S15. Versions, tags, metas

- Spike: `package.json` `1.0.0-spike` (valid semver), `SdkInfo` Major 1 Minor 0 Protocol 1, CHANGELOG `## 1.0.0-spike`; tag `v1.0.0-spike` on the branch head once its CI run is green. v1: `1.0.0`, tag `v1.0.0` after the archive commit's CI is green (as v0).
- Every new imported file and folder gets a `.meta` with a fresh GUID (`uuidgen | tr -d - | tr A-Z a-z`), copied from the existing formats: folder (`folderAsset: yes`, `DefaultImporter`), `.md`/`.json`/`.txt` (`TextScriptImporter`), `.cs` (`MonoImporter`), `.asmdef` (`AssemblyDefinitionImporter`), `.jslib` (`PluginImporter` with only `WebGL` enabled, `Any` and `Editor` disabled). `Tools~/check-metas.sh` checks both directions for `Runtime/`, `Testing/`, `Tests/`, `openspec/` and root files, skipping `.`/`~` folders.

## Risks / Trade-offs

- [Chang's host side changes its wire form] → the SDK accepts objects and JSON strings on both channels, so only the sending side would need a change in the `.jslib`.
- [`ready` posted to four target origins looks odd in the console] → browsers drop non-matching targets silently; the alternative (`*`) would leak nothing but is banned by the protocol spec's origin rule.
- [IL2CPP stripping removes model members used only by Newtonsoft] → `[Preserve]` on model types and their properties (no `link.xml`: Unity does not read it in packages), the smoke build at High stripping and the WebGL build job; Myth Army's spike build catches it earlier.
- [Unity ID with two-factor sign-in blocks game-ci activation] → the owner checks after adding the secrets; fallback is the game-ci documented activation for that case, decided then.
- [The token sits in the address bar while the Unity loader downloads, before `BeforeSceneLoad`] → spec allows it ("after the first frame"); a game's WebGL template may strip earlier.
- [Cloudflare Access on dev game sites (Chang design R2)] → in Chang's Android WebView the main frame may go to `https://kruchaang.cloudflareaccess.com` for the Access login; `changHost` exists only on the game origin, so the SDK sees it only once the game page loads. The Access redirect back to the game cannot carry the URL fragment (it never reaches the server), so a first open that needs the Access login may start without `#host=chang&v=1` and report standalone; checked in Chang's Android check of the dev site, and the fix, if needed, is on the Chang side (open the game again after the login).
- [Platform tags `contracts-v1.0.0` and `vectors-v1.0.0` do not exist yet] → §4/§8 use the D3 names and note any later rename in CHANGELOG; §11 is blocked until the vectors tag exists.
- [A standalone guest's progress is lost to the account when the Google account already exists] → accepted for v1 (Non-Goals), shown in the README.

## Migration Plan

1. Spike (§1–§6) on branch `DeMoZ/games-sdk-v1`; tag `v1.0.0-spike`; Myth Army's spike references it.
2. §7 removes v0; Myth Army moves to v1 in `myth-army-web` (its tasks follow the README).
3. `v1.0.0` after archive. Rollback for a game: point its manifest back at `#v1.0.0-spike` or `#v0.1.0`.

## Open Questions

- **Wrong `v` in the fragment:** the protocol spec does not say; the SDK treats `#host=chang&v=2` as standalone (the catalog's `protocol` field keeps a host from opening a game with a version it does not speak).
- **Wrong `v` in a message:** not specified; the SDK ignores it and answers `unsupported-version` only when it has an `id`.
- **`error` direction:** Chang design D4 says `error` goes either way; the protocol spec lists it only game → host. The SDK accepts `error` from the host as a reply (`replyTo`) and sends it for unknown requests.
- **Reply id:** D4 does not say how `auth.token` / `purchase.result` name their request; the SDK expects the request's `id` in the reply envelope. Chang's `GameBridge` (task 3.3) must do the same.
- **Wire form (confirmed by the Chang host side):** on the window channel Chang posts each envelope as a structured object with `targetOrigin` set to the game origin, and accepts an object or a JSON string from the game; the AndroidX WebMessage bridge behind `changHost` carries strings only. The SDK sends objects to `window.parent`, strings to `changHost.postMessage`, and accepts an object or a JSON string on either channel.
- **`safeArea` shape:** not defined in D4; the SDK reads `{top, right, bottom, left}` in CSS pixels, defaulting to zeros.
- **Navigate fragment:** D4 passes only `token`, `env`, `return`; UI and learn languages, platform and safe area are then unknown (the SDK reports defaults: `platform` `webgl`, languages null). Navigate mode is part of the spike because Chang task 5.2 tests it with Myth Army, though the brief named only the `#host=chang&v=1` marker.
- **Google sign-in:** the brief says a GIS popup; Chang design D2 says Google Identity Services, but Chang's code uses an OpenID Connect popup with a `google-auth/` page (no GIS library) and documents why. The SDK follows Chang's code.
- **Learning rules scope:** Part C lists four rules; the `learning-rules` spec says the SDK runs "every vector case". The SDK runs the four rule files; `writer-merge` and `guest-merge` belong to the backend and Chang. If the platform wants the SDK to pass them too, it is an additive follow-up.
- **API field names and empty save:** D3 gives shapes but not field casing or the empty-save answer (404 vs revision 0); the SDK accepts both for the save and follows `contracts-v1.0.0` / `docs/API.md` once they exist.
- **`LocalizationTable`:** kept (Myth Army reads its own CSV with it); launch `uiLang` is a language value whose mapping to the table's column names is Myth Army's.
