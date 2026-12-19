# ChangGamesSdk

Client library for Unity WebGL games that Chang (KruChaang) opens in a full-screen frame or that run on their own page: host bridge (protocol 1), player session, backend client, content client, learning rules, and testing fakes. Dependencies: `com.unity.nuget.newtonsoft-json`, `com.unity.modules.unitywebrequest`, `com.unity.modules.audio`, `com.unity.modules.unitywebrequestaudio`, `com.unity.services.authentication`.

## Consume it

Add the package to the game project's `Packages/manifest.json` by git URL with a version tag:

```json
"com.kruchaang.games.sdk": "https://github.com/DeMoZ/ChangGamesSdk.git#v1.0.0"
```

For local development of the SDK itself use a path instead: `"com.kruchaang.games.sdk": "file:/path/to/ChangGamesSdk"`.

Assemblies:

- `KruChaang.Games.Sdk` (`Runtime/`): the v1 client library, namespace `KruChaang.Games`.
- `KruChaang.Games.Sdk.Testing` (`Testing/`): `FakeHost`, `FakeBackend`, `FakeStandaloneAuth`, `FakeGoogleIdTokenSource`, and `ImmediateDelay`, namespace `KruChaang.Games.Testing`.
- `KruChaang.Games.Sdk.Tests` (`Tests/Editor/`): EditMode tests; add the package name to `"testables"` in the project manifest to run them.

## Host bridge

`HostBridge` tells the game whether Chang hosts it and speaks protocol 1 with the host. Create it once at startup and wait for `Started` before reading the player or drawing a login:

```csharp
var options = new HostBridgeOptions { LogTraffic = Debug.isDebugBuild };
if (Debug.isDebugBuild)
{
    options.ExtraHostOrigins.Add("http://localhost:8001");
}

var bridge = HostBridge.Create(options);
var start = await bridge.Started;
if (start.IsHosted)
{
    var launch = start.Launch;
}
```

- Create the bridge at startup and wait for `Started` (up to 5 s of real time when a host may answer). Show no login while waiting: the host's player is used when `IsHosted` is true.
- `HostBridge.Mode` is `HostMode.Standalone`, `HostMode.Bridge` (window or Android `changHost` channel) or `HostMode.Navigate` (the page was opened with `#host=chang&v=1&token=...&env=...`; the SDK clears the fragment, sends no `ready` and has no request channel, so `RequestTokenAsync` fails and `Exit` navigates to the `return` URL or to Chang's games page).
- While hosted, show a visible exit control that calls `HostBridge.Exit`.
- `HostBridge.Paused` and `HostBridge.Resumed`: set `Time.timeScale` and `AudioListener.pause`.
- `HostBridge.BackRequested` (Android system Back): show an exit confirmation or call `Exit`. With no subscriber the SDK sends `exit` with the reason `back` at once; Chang closes the game after 2 s without an answer.
- `HostBridge.RequestTokenAsync` asks the host for a fresh token (`auth.refresh`, fails after 10 s).
- `HostBridgeOptions.ExtraHostOrigins` adds host origins such as `http://localhost:8001` and is for development builds only. `Transport` and `Fragment` override the platform transport and the page fragment (Editor tests); `LogTraffic` logs message types and request ids, never payloads or tokens.
- Only these origins are accepted as the host: `https://kruchaang.win`, `https://www.kruchaang.win`, `https://staging.kruchaang.win`, `https://dev.kruchaang.win`. Tokens stay in memory.

### Check the bridge in a browser

The host project `.ci/HostProject` has a smoke scene (`BridgeSmoke`) that shows the bridge state. Build it, then serve the build and the fake host pages:

```bash
"/Applications/Unity/Hub/Editor/6000.3.12f1/Unity.app/Contents/MacOS/Unity" -batchmode -quit -nographics -projectPath .ci/HostProject -executeMethod SmokeBuild.WebGL -logFile -
bash .ci/bridge-test/make-changhost-page.sh
python3 -m http.server 8000 -d .ci/HostProject/Build/WebGL
python3 -m http.server 8001 -d .ci/bridge-test
```

Open in desktop Chrome:

- `http://localhost:8001/parent.html`: the game runs in an iframe and shows Hosted dev; the buttons Pause, Resume and Back drive it; "Refresh token" and "Exit" show in the parent log.
- `http://localhost:8000/`: Standalone at once. `http://localhost:8000/#host=chang&v=1` opened directly: Standalone after about 5 s.
- `http://localhost:8000/index-changhost.html#host=chang&v=1`: Hosted through the injected `changHost` object.
- `http://localhost:8000/#host=chang&v=1&token=<fake JWT from parent.html>&env=dev&return=http%3A%2F%2Flocalhost%3A8001%2Fparent.html`: Hosted via navigate, no fragment in the address bar, Exit goes to `parent.html`.

## Player session

`PlayerSession` resolves the player's identity, access token, environment, and URLs after `HostBridge.Started`:

```csharp
var session = await PlayerSession.CreateAsync(bridge, new PlayerSessionOptions
{
    GameId = "mytharmy",
    GoogleWebClientId = "<KruChaang Web OAuth client id>",
    EditorEnvironment = GameEnvironment.Dev
});

if (session.State == SessionState.NeedsSignIn)
{
    await session.SignInWithGoogleAsync();
}
```

- **Hosted vs standalone**: when `HostBridge.IsHosted`, `PlayerSession.IsHosted` is true, `PlayerSession.State` is `SessionState.SignedIn`, and no login screen is shown. The session uses the host's token, environment, `ApiUrl`, `ContentUrl`, `UiLanguage`, `LearnLanguage`, and `IsGuest`. In bridge mode, tokens under 5 minutes from expiry (or with unreadable `exp`) are refreshed via `auth.refresh`; in navigate mode, `TokenExpiring` is raised and `ReturnForNewToken` navigates back with `#game=<GameId>`. If the backend rejects the host token with 401 twice, the session drops the host token and switches to `SessionState.NeedsSignIn`.
- **Standalone**: the environment comes from the page hostname (`dev-*`, `localhost`, `127.0.0.1` → `dev`; otherwise `production`; `EditorEnvironment` in the Editor). A cached Unity Authentication session is restored automatically; otherwise `State` is `SessionState.NeedsSignIn` and the game offers `SignInWithGoogleAsync` and `SignInAsGuestAsync`. For a standalone guest, `ContinueWithGoogleAsync` links the Google account (keeping the player id) or, if that Google account already belongs to another player, signs out the guest and signs in as that player (guest progress is not merged). `SignOut` clears the standalone session; it does nothing while hosted.
- **WebGL Google sign-in setup**:
  - Copy `WebGLTemplates~/google-auth/` (containing `index.html`) into the game's WebGL template so `<game-origin>/<path>/google-auth/` is served alongside the game.
  - Link the game's Unity project to Chang's Unity Cloud project so standalone players share the same Unity player ids as Chang.
  - Configure `PlayerSessionOptions.GoogleWebClientId` with the public OAuth Web client id and add each game site's origin and `<game-origin>/google-auth/` redirect URI to the Google OAuth client in Google Cloud Console.

## Backend client

`BackendClient` calls the KruChaang backend API v1 with a bearer token from `IAccessTokenSource` (for example `PlayerSession` or `HostTokenSource`):

```csharp
var client = new BackendClient(apiUrl, new UnityWebRequestTransport(), tokenSource);
var player = await client.GetMeAsync();
var progress = await client.GetProgressAsync("Thai");
var merged = await client.PostChangedLogsAsync("Thai", changedWords, changedSentences);
var save = await client.GetSaveAsync("mytharmy");
var saveResult = await client.PutSaveAsync("mytharmy", save.Revision, "{\"wave\":3}");
if (saveResult.IsConflict)
{
    var current = saveResult.Current;
}
var owned = await client.GetEntitlementsAsync();
```

- `GetMeAsync` returns `BackendPlayer` (`PlayerId`, `Env`, `SignInProvider`).
- `GetProgressAsync` and `PostChangedLogsAsync` read and merge `ProgressLogs` (`Words` and `Sentences` of `ProgressLog` / `LogAnswer`; lists are never null). Post only changed logs; the backend merges and returns the merged logs for those keys.
- `GetSaveAsync` returns `GameSave` (`Revision`, `DataJson`; revision 0 and null data when no save exists). `PutSaveAsync` writes raw JSON without re-serializing and returns `SaveResult` (`Status` of `SaveStatus.Saved` or `SaveStatus.Conflict`, `Revision`, `Current`). A 409 returns a conflict carrying the current save rather than throwing.
- `GetEntitlementsAsync` returns the list of active owned product ids.
- Retries and errors: 429, 5xx and network errors (status 0) are retried up to 3 times using `Retry-After` seconds when provided, else 1, 2 and 4 seconds of real time via `IRealtimeDelay` (`UnityRealtimeDelay` at runtime, `ImmediateDelay` in tests). On 401 the client calls `GetTokenAsync` with `forceRefresh: true` once and retries; a second 401 calls `ReportUnauthorized` and throws `BackendException` with `IsUnauthorized`. Other non-2xx statuses throw `BackendException` (`Status`, `Code`, `Message`, `IsUnauthorized`). The log callback receives only the method, path and status.
- `IHttpTransport` is the HTTP seam; `UnityWebRequestTransport` is the runtime implementation and works in WebGL.

## Content

`ContentClient` reads the published content base and word sound files of the current environment without sending a bearer token. `PlayerSession.Content` exposes a preconfigured instance:

```csharp
var contentBase = await session.Content.GetBaseAsync();
var clip = await session.Content.LoadSoundAsync(contentBase.Words[0].Media.Sound.Female);
session.Content.Release(contentBase.Words[0].Media.Sound.Female);
```

- `GetManifestAsync` reads `<contentUrl>manifest.json` (`ContentManifest`: `ContentVersion`, `PublishedAt`).
- `GetBaseAsync` reads the manifest, then `<contentUrl><contentVersion>/base.json` into `ContentBase` (`Schema`, `ContentVersion`, `LearnLanguage`, `Books`, `Words`, `Sentences`, `ContentWord`, `ContentSentence`, `SentenceWord`, `SentenceWordModifiers`, `WordMedia`, `VoicePair`), caching one base per content version in memory. An unknown `schema` value fails with an error naming it.
- `LoadSoundAsync` validates the relative path with `MediaPath` (refusing empty, absolute, scheme, `..` or backslash paths without sending a request), escapes each path segment, loads via `IAudioClipLoader` (`UnityAudioClipLoader` at runtime), and caches the clip until `Release` or `ReleaseAll` is called.

## Learning rules

`LearningRules` implements the deterministic learning rules shared with Chang and the backend:

- `LearningRules.UpdateMark` → `MarkUpdateResult` (`Mark`, `SuccessSequence`) for `LearningQuestionKind` (`Demonstration`, `SelectWord`, `MatchWords`, `SentenceSelectWord`).
- `LearningRules.AppendAnswer` appends a `LogAnswer` normalized to UTC milliseconds and trims to `LearningRules.LogLimit` (10).
- `LearningRules.GetHiddenWordIndices` returns the hidden word indices of a sentence for a given mark.
- `LearningRules.CheckSentence` checks `SentenceCheckWord` entries by `LearnWord` and returns `SentenceCheckResult` (`IsCorrect`, `WrongWordKeys`).

The test vectors (`mark-update.json`, `log-append.json`, `sentence-hidden-words.json`, `sentence-check.json`) and their pinned tag (`VERSION.txt`) are committed under `Tests/Editor/LearningVectors/`. To move the pin to a newer platform vectors release:

```bash
bash "Tools~/fetch-vectors.sh" vectors-vX.Y.Z
```

Then run the EditMode tests, update `LearningRules` if any rule changed, and record the new tag in `CHANGELOG.md`.

## Purchases and sign-in

```csharp
var outcome = await session.PurchaseAsync("mytharmy.full");
if (outcome.Result == PurchaseResult.SignInNeeded)
{
    session.RequestSignIn();
}
else if (outcome.IsOwned)
{
    UnlockFullGame();
}
```

- `PlayerSession.PurchaseAsync` sends `purchase.request` through `HostBridge.RequestPurchaseAsync` (`ProtocolBridge.RequestPurchaseAsync`, 300 s timeout) and maps the reply to `PurchaseResult` (`Success`, `Cancelled`, `Failed`, `NotAvailable`, `SignInNeeded`). After `Success`, it re-reads `BackendClient.GetEntitlementsAsync` and sets `PurchaseOutcome.IsOwned` to true only if the backend lists the product.
- Standalone and navigate sessions return `PurchaseResult.NotAvailable` without sending a message.
- `PlayerSession.RequestSignIn` (forwarding `HostBridge.RequestSignIn`) sends `signin.request` while bridge-hosted so Chang can close the game and open its sign-in flow; it returns `false` standalone.

## Run without Chang

`KruChaang.Games.Sdk.Testing` (namespace `KruChaang.Games.Testing`) provides `FakeHost`, `FakeBackend`, `FakeStandaloneAuth`, `FakeGoogleIdTokenSource`, and `ImmediateDelay` so a game can run in the Editor and in tests without Chang or a live backend:

```csharp
var fakeBackend = new FakeBackend();
var fakeHost = new FakeHost { Backend = fakeBackend };
fakeHost.Install();

var bridge = HostBridge.Create(new HostBridgeOptions
{
    Transport = fakeHost,
    Fragment = "#host=chang&v=1"
});
var session = await PlayerSession.CreateAsync(bridge, new PlayerSessionOptions
{
    GameId = "mytharmy",
    HttpTransport = fakeBackend
});
```

- `FakeHost.Install` adds a hidden runner that calls `FakeHost.Flush` every frame in play mode; in unit tests, call `Flush` explicitly to deliver queued host replies. Configure `Launch`, `Silent`, `NextToken`, and `PurchaseResults`, or call `Pause`, `Resume`, and `Back`.
- `FakeBackend` implements `IHttpTransport` in memory with token validation, progress logs, game save revisions (409 on conflict), `Grant` / `Revoke` entitlements, and `FailNext`.
- The `KruChaang.Games.Sdk.Testing` assembly compiles only when `UNITY_EDITOR || KRUCHAANG_GAMES_FAKE_HOST` is defined. Add `KRUCHAANG_GAMES_FAKE_HOST` in Player Settings only for standalone development builds that use the fakes; release WebGL builds exclude them automatically.

## Tests and CI

The host project `.ci/HostProject` (pinned to Unity `6000.3.12f1`) mounts this package via `file:../../..` and lists `"com.kruchaang.games.sdk"` in `"testables"` for both local runs and CI. Close any Unity Editor that has `.ci/HostProject` open, then run the EditMode tests and the `.meta` check from the repo root:

```bash
"/Applications/Unity/Hub/Editor/6000.3.12f1/Unity.app/Contents/MacOS/Unity" -batchmode -nographics -projectPath .ci/HostProject -runTests -testPlatform EditMode -testResults "$TMPDIR/sdk-editmode.xml" -logFile -
bash "Tools~/check-metas.sh"
```

- `Tools~/check-metas.sh` checks that every imported file and folder has a committed `.meta` with a unique GUID and no orphaned `.meta` remains (paths starting with `.` or ending with `~` are not imported by Unity).
- `.github/workflows/ci.yml` runs on pushes (all branches and `v*` tags) and pull requests into `main` with three jobs: `meta-check` (runs `bash "Tools~/check-metas.sh"`), `editmode-tests` (`game-ci/unity-test-runner@v4` on `.ci/HostProject`, failing if no tests ran or if Unity wrote changes into the package), and `webgl-build` (`game-ci/unity-builder@v4` building the `BridgeSmoke` scene for WebGL with High managed stripping).
- Required GitHub Actions repository secrets for `editmode-tests` and `webgl-build`: for Unity 6000.3 Personal in CI, set `UNITY_EMAIL` and `UNITY_PASSWORD` and omit `UNITY_LICENSE` so `game-ci` uses `personal` activation (`UNITY_LICENSE` is only for license-file activation).

## Versioning

Semver tags `vX.Y.Z`; a breaking change raises the major version. Each game package declares the SDK version it needs as a dependency in its `package.json`, so a mismatch fails package resolution or compilation. `SdkInfo.Major`, `SdkInfo.Minor`, and `SdkInfo.Protocol` expose the SDK and protocol versions as constants.

## Migration from v0

| v0 type | v1 replacement |
|---|---|
| `IMinigame`, `IGameHost` | Create `HostBridge` at startup, await `Started`, react to `Paused` / `Resumed` / `BackRequested`, and call `Exit` |
| `MinigameDefinition` | Delete the asset; register the game in KruChaangPlatform's `catalog/dev.json` and `catalog/production.json` |
| `IGameSave`, `GameSaveSlot` | Read and write game saves with revision numbers through `BackendClient` (`GetSaveAsync`, `PutSaveAsync`) |
| `IQuestionService`, `IQuestionSession`, `QuestionPreset`, `QuestionAvailability`, `AnswerResult` | Render the question panel in the game, load words and sentences with `ContentClient`, apply answers with `LearningRules`, and post changed logs with `BackendClient` |
| `IEntitlements`, `ProductInfo`, `PurchaseResult` (v0) | Read owned products through `BackendClient.GetEntitlementsAsync`; request purchases and sign-in through `HostBridge` / `PlayerSession` |
| `IPlayerContext` | Use `PlayerSession` (`IsHosted`, `IsGuest`, `Environment`, `UiLanguage`, `LearnLanguage`) |
| `IGameLocalization`, `IGameAudio`, `IGameTheme` | Use `LocalizationTable` for game CSVs and manage game audio/theme assets directly |
| `FakeGameHost` and v0 fakes | Use `FakeHost`, `FakeBackend`, and `FakeStandaloneAuth` in `KruChaang.Games.Sdk.Testing` |
