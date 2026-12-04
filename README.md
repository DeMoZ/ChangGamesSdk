# ChangGamesSdk

The contract between the Chang (KruChaang) host app and its minigames. A game implements `IMinigame` and talks to the host only through `IGameHost`; the host (Chang) implements the services behind it. The package has no dependency other than Unity's uGUI package (which includes TextMeshPro).

## Consume it

Add the package to the game project's `Packages/manifest.json` by git URL with a version tag:

```json
"com.kruchaang.games.sdk": "https://github.com/DeMoZ/ChangGamesSdk.git#v0.1.0"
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

## Versioning

Semver tags `vX.Y.Z`; a breaking change raises the major version. Chang compiles exactly one SDK version. Each game package declares the SDK version it needs as a dependency in its `package.json`, so a mismatch fails package resolution or compilation. `SdkInfo.Major` and `SdkInfo.Minor` are for logs and docs only.
