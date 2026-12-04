# Design

Part B of the plan in Chang change `army-quiz-minigame`, copied here as the SDK own design.

## The contract

Layout (package at the repo root):

```
ChangGamesSdk/
  package.json            com.kruchaang.games.sdk, 0.1.0, dependency com.unity.ugui
  README.md, CHANGELOG.md
  Runtime/                KruChaang.Games.Sdk.asmdef
  Testing/                KruChaang.Games.Sdk.Testing.asmdef (FakeGameHost and friends)
  Tests/Editor/           KruChaang.Games.Sdk.Tests.asmdef
  openspec/               own planning; first change seeded from this plan
```

Contract (`KruChaang.Games`):

| Type | Members |
|---|---|
| `SdkInfo` | `const int Major = 0`, `const int Minor = 1` |
| `MinigameDefinition : ScriptableObject` | `Id`, `TitleKey`, `TitleFallback`, `DescriptionKey`, `DescriptionFallback`, `Sprite Icon`, `TextAsset Localization`, `EntryAddress`, `RequiresPlayedWords` |
| `IMinigame` (on the entry prefab) | `Launch(IGameHost host, RectTransform root)`, `SetPaused(bool)`, `End()` |
| `IGameHost` | `Player`, `Save`, `Questions`, `Entitlements`, `Localization`, `Audio`, `Theme`, `RequestExit()` (ends the game exactly once: closes the open session, calls `End` once, flushes the save, raises the exit; later calls do nothing), `RequestSignIn()` (for a guest the host ends the game through the exit path, then shows sign-in, and does not relaunch it; for a signed-in player it does nothing) |
| `IPlayerContext` | `IsGuest`, `NativeLanguage`, `LearnLanguage` |
| `IGameSave` | `GameSaveSlot Load()` (never null: an empty slot when nothing is stored), `Store(GameSaveSlot)`, `Flush()` |
| `GameSaveSlot` | `Version`, `long MergeRank`, `Json` |
| `IQuestionService` | `QuestionAvailability GetAvailability(QuestionPreset)`, `IQuestionSession Open(QuestionPreset, RectTransform area)` (returns null when the preset is not available) |
| `IQuestionSession` | `event Action<AnswerResult> Answered`, `event Action Closed`, `IsOpen`, `Close()` |
| `QuestionPreset` | `Kind` (`SelectWord`, `BuildSentence`), `Prompt` (`LearnWord`, `Translation`, `SoundOnly`), `Options`, `WordsToPlace`, `ExtraWords`, `ShowTransliteration`, `ShowTranslation` |
| `QuestionAvailability` | `State` (`Available`, `NeedsPlayedWords`, `NeedsPlayedSentences`, `Unsupported`), `MinWords` |
| `AnswerResult` | `IsCorrect`, `Kind` |
| `IEntitlements` | `Has`, `GetProduct`, `Purchase`, `event Changed` |
| `ProductInfo`, `PurchaseResult` | `Id`, `CanPurchase`, `NeedsSignIn`, `PriceText`; `Success`, `Cancelled`, `Failed`, `NotAvailable`, `NeedsSignIn` |
| `IGameLocalization` | `Get(key, fallback)`, `event Changed` |
| `LocalizationTable` | `static Parse(string csv)` (RFC 4180 quoting: commas, quotes, line breaks), `TryGet(key, languageName, out text)` with the English column as fallback, `Keys` |
| `IGameAudio` | `Muted`, `PlayOneShot(AudioClip, float)` |
| `IGameTheme` | `Font`, `BoldFont`, `Accent`, `Surface`, `Text`, `Positive`, `Negative` |

Testing assembly (`defineConstraints` `UNITY_EDITOR || KRUCHAANG_GAMES_FAKE_HOST`: it compiles in the Editor, and in a standalone player build only when that scripting define is set): `FakeGameHost` (all services in memory; `End()` and `RequestExit()` reach the game's `End` at most once, also when called from inside `End` or a session's closed handler; `ExitRequested` and `SignInRequested` events; for a guest `RequestSignIn()` runs the exit path first, then clears the guest flag and raises `SignInRequested`; for a signed-in player it does nothing), `FakePlayerContext` (settable `IsGuest`), `MemoryGameSave`, `FakeQuestionService` (a runtime-built uGUI panel in the given area with "Right" / "Wrong" buttons and the preset described in text; also scriptable from tests: `AnswerNext(bool)`), `FakeEntitlements` (`Grant`, `Revoke`, configurable `CanPurchase` and price, `NeedsSignIn` / `PurchaseResult.NeedsSignIn` while the player context is a guest), `FakeLocalization` (an optional `LocalizationTable` and language; returns the table text, else the fallback), `FakeAudio`, `FakeTheme` (TMP default font). Versioning: semver tags `vX.Y.Z`; a breaking change raises `Major`; a project compiles exactly one SDK version, so a definition carries no version field.

