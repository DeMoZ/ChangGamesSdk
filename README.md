# ChangGamesSdk

Client library for Unity WebGL games that Chang (KruChaang) opens in a full-screen frame or that run on their own page: the host bridge (protocol 1) and the backend client. The v0 contract (`IMinigame`, `IGameHost`, the fake host) is still in the package and is removed in `1.0.0`. Dependencies: `com.unity.ugui` (v0 types only), `com.unity.nuget.newtonsoft-json`, `com.unity.modules.unitywebrequest`.

## Consume it

Add the package to the game project's `Packages/manifest.json` by git URL with a version tag:

```json
"com.kruchaang.games.sdk": "https://github.com/DeMoZ/ChangGamesSdk.git#v1.0.0-spike"
```

For local development of the SDK itself use a path instead: `"com.kruchaang.games.sdk": "file:/path/to/ChangGamesSdk"`.

Assemblies:

- `KruChaang.Games.Sdk` (`Runtime/`): the contract, namespace `KruChaang.Games`.
- `KruChaang.Games.Sdk.Testing` (`Testing/`): the fake host and in-memory fakes.
- `KruChaang.Games.Sdk.Tests` (`Tests/Editor/`): EditMode tests; add the package name to `"testables"` in the project manifest to run them.

## Run a game with the fake host

In a development scene, create a `FakeGameHost`, instantiate the game's entry prefab and launch it:

```csharp
var host = new FakeGameHost();
var game = Instantiate(entryPrefab, canvasRoot).GetComponent<IMinigame>();
host.Launch(game, canvasRoot);
```

The fake host keeps everything in memory. Its question service draws a small panel with "Right", "Wrong" and "Close" buttons in the area the game passes; tests can answer with `AnswerNext(bool)`. `RequestExit` closes the open question session, calls `End` once, flushes the save and raises the exit. `RequestSignIn` for a guest ends the game through the exit path and the host then shows sign-in without relaunching it; for a signed-in player it does nothing. `IGameSave.Load()` never returns null (an empty `GameSaveSlot` when nothing is stored), and `IQuestionService.Open` returns null for a preset that is not available. Set `host.FakePlayer.IsGuest = true` to test the sign-in flow, and use `host.FakeEntitlements.Grant("product")` to unlock products.

The Testing assembly compiles only in the Editor or when the scripting define `KRUCHAANG_GAMES_FAKE_HOST` is set. A standalone development player build (for example a MythArmy DevScene or StressScene) must add that define in Player Settings. `FakeTheme` needs the TMP Essential Resources imported (Window > TextMeshPro > Import TMP Essential Resources); without them its fonts are null.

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

- Create the bridge at startup and wait for `Started` (up to 5 s of real time when a host may answer). Show no login while waiting: the host's player is used when `start.IsHosted`.
- `bridge.Mode` is `HostMode.Standalone`, `HostMode.Bridge` (window or Android `changHost` channel) or `HostMode.Navigate` (the page was opened with `#host=chang&v=1&token=...&env=...`; the SDK clears the fragment, sends no `ready` and has no request channel, so `RequestTokenAsync` fails and `Exit` navigates to the `return` URL or to Chang's games page).
- While hosted, show a visible exit control that calls `bridge.Exit("player")`.
- `bridge.Paused` and `bridge.Resumed`: set `Time.timeScale` and `AudioListener.pause`.
- `bridge.BackRequested` (Android system Back): show an exit confirmation or call `bridge.Exit("back")`. With no subscriber the SDK sends `exit` with the reason `back` at once; Chang closes the game after 2 s without an answer.
- `bridge.RequestTokenAsync()` asks the host for a fresh token (`auth.refresh`, fails after 10 s).
- `HostBridgeOptions.ExtraHostOrigins` adds host origins such as `http://localhost:8001` and is for development builds only. `Transport` and `Fragment` override the platform transport and the page fragment (Editor tests); `LogTraffic` logs message types and request ids, never payloads or tokens.
- Only these origins are accepted as the host: `https://kruchaang.win`, `https://www.kruchaang.win`, `https://staging.kruchaang.win`, `https://dev.kruchaang.win`. Tokens stay in memory.

## Check the bridge in a browser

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

## Backend client (spike)

After `HostBridge.Started`, read the player and the learning progress with the host's token:

```csharp
var start = await bridge.Started;
var tokens = new HostTokenSource(bridge.Protocol);
var client = new BackendClient(start.Launch.ApiUrl, new UnityWebRequestTransport(), tokens);
var player = await client.GetMeAsync();
var progress = await client.GetProgressAsync("Thai");
```

- `HostTokenSource` returns the launch token and, with `GetTokenAsync(true)`, asks the host for a new one (`auth.refresh`).
- `GetMeAsync()` returns a `BackendPlayer` (`PlayerId`, `Env`, `SignInProvider`); `GetProgressAsync(lang)` returns `ProgressLogs` with `Words` and `Sentences` (`ProgressLog`, `LogAnswer`); the lists are never null.
- A status outside 200-299 throws `BackendException` (`Status`, `Code`, `Message`, `IsUnauthorized`). The log callback gets only the method, the path and the status.
- `IHttpTransport` is the seam for tests; `UnityWebRequestTransport` is the real one and works in WebGL.

## Tests and CI

The host project `.ci/HostProject` (pinned to Unity `6000.3.12f1`) mounts this package via `file:../../..` and lists `"com.kruchaang.games.sdk"` in `"testables"` for both local runs and CI. Close any Unity Editor that has `.ci/HostProject` open, then run the EditMode tests and the `.meta` check from the repo root:

```bash
"/Applications/Unity/Hub/Editor/6000.3.12f1/Unity.app/Contents/MacOS/Unity" -batchmode -nographics -projectPath .ci/HostProject -runTests -testPlatform EditMode -testResults "$TMPDIR/sdk-editmode.xml" -logFile -
bash "Tools~/check-metas.sh"
```

- `Tools~/check-metas.sh` checks that every imported file and folder has a committed `.meta` with a unique GUID and no orphaned `.meta` remains (paths starting with `.` or ending with `~` are not imported by Unity).
- `.github/workflows/ci.yml` runs on pushes (all branches and `v*` tags) and pull requests into `main` with two jobs: `meta-check` (runs `bash "Tools~/check-metas.sh"`) and `editmode-tests` (`game-ci/unity-test-runner@v4` on `.ci/HostProject`, failing if no tests ran or if Unity wrote changes into the package).
- Required GitHub Actions repository secrets for `editmode-tests`: for Unity 6000.3 Personal in CI, set `UNITY_EMAIL` and `UNITY_PASSWORD` and omit `UNITY_LICENSE` so `game-ci` uses `personal` activation (`UNITY_LICENSE` is only for license-file activation).

## Versioning

Semver tags `vX.Y.Z`; a breaking change raises the major version. Chang compiles exactly one SDK version. Each game package declares the SDK version it needs as a dependency in its `package.json`, so a mismatch fails package resolution or compilation. `SdkInfo.Major` and `SdkInfo.Minor` are for logs and docs only.
