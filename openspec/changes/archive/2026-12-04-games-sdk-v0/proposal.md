# Proposal

## Why

Chang (the host app) and its minigames live in separate repositories. They need one small contract so a game can be developed, tested and released without Chang, and Chang can load any game that follows it. This change creates that contract and a fake host for standalone development. It was planned in Chang's change `army-quiz-minigame` (issue https://github.com/DeMoZ/Chang/issues/132).

## What Changes

- UPM package `com.kruchaang.games.sdk` `0.1.0` (Unity 6000.3, depends only on `com.unity.ugui`): the contract types of design Part B (`IMinigame`, `IGameHost` and its services, `MinigameDefinition`, `QuestionPreset`, `LocalizationTable`, ...).
- A testing assembly with `FakeGameHost` and in-memory fakes of every service.
- EditMode tests for the fakes and `LocalizationTable`.

Out of scope: Chang's host implementation, any game, real purchase providers.
