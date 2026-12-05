# Proposal

## Why

Chang's change `web-minigames` (repo `DeMoZ/Chang`, design Part C) replaces games compiled into Chang with web games: each game is its own web build opened full screen by Chang (iframe, Android WebView or a full-page navigation) or played standalone, and one backend owns the player's data. The v0 contract (`IMinigame` / `IGameHost`, a host inside the same Unity player) no longer fits. Unity-made games (Myth Army first) need a C# client for protocol 1, the backend, the content base and the learning rules. Chang task 2.1 needs the bridge spike first, Chang task 11.2 the full package.

## What Changes

- **BREAKING** `com.kruchaang.games.sdk` `1.0.0` (major bump): the v0 contract (`IMinigame`, `IGameHost` and its services, `MinigameDefinition`, the v0 fakes) is removed after the spike. `LocalizationTable` stays.
- **Spike first, tag `v1.0.0-spike`** (the v0 types still in the package so Myth Army's current build keeps compiling):
  - `HostBridge`: protocol 1 for a Unity WebGL game: hosting mode from the URL fragment (`#host=chang&v=1`, or the navigate fragment with the token), `ready` → 5 s wait for `launch`, `auth.refresh` / `auth.token` matched by request id, `exit`, `pause` / `resume`, `back` (Android system Back), unknown types and versions handled per the protocol; transports `window.parent.postMessage` with an exact host origin allowlist and the Android WebView's injected `changHost` object. The logic is pure C#, tested in EditMode with a fake transport; the `.jslib` is a thin transport.
  - Minimal `BackendClient`: `GET /v1/me`, `GET /v1/me/progress/{lang}` with the bearer token over `UnityWebRequest`, behind an HTTP seam.
  - GitHub Actions CI running the EditMode tests (game-ci on a small host project in `.ci/HostProject`), plus a missing-`.meta` check.
- **Then `v1.0.0`**:
  - `PlayerSession`: the host's token (refreshed through the host), or standalone sign-in with the Unity Authentication SDK (Google through a popup `.jslib` like Chang's, or guest), environment from the page hostname.
  - Full `BackendClient`: retries, 401 handling, changed-log writes, game save with revision and 409, entitlements.
  - `ContentClient`: content manifest, `base.json`, word sounds.
  - `LearningRules`: mark update, log append, sentence hidden words, sentence check, passing the platform's vectors `vectors-v1.0.0`.
  - `purchase.request` / `signin.request`.
  - `FakeHost` and `FakeBackend` replacing the v0 fakes for standalone development and tests.
  - A WebGL build check in CI; README and CHANGELOG for v1.

Out of scope: the host side (Chang), the backend (KruChaangPlatform), Myth Army's integration (change `myth-army-web`), payments, merging a standalone guest's progress into an existing Google account, a TypeScript SDK.

## Capabilities

### New Capabilities
- `host-bridge`: how a game detects its host and speaks protocol 1 with it: hosting modes, envelope, origin rules, both transports, launch wait, requests and replies, pause/resume/exit, purchase and sign-in requests, token hygiene.
- `player-session`: who the player is in a game and which token, environment and URLs it uses: hosted token and its refresh, rejected tokens, standalone environment, Google and guest sign-in, sign-out.
- `backend-client`: the game's calls to the backend API v1: player, progress read and changed-log write, game save with revision, entitlements, retries and errors.
- `content-client`: reading the published content base and its sound files by content version.
- `learning-rules`: the learning rules a game applies to answers, checked against the platform's pinned test vectors.
- `fake-host`: running and testing a game without Chang and without the real backend.
- `sdk-release`: CI, `.meta` completeness, versions and tags of the package.

### Modified Capabilities
- `games-sdk`: the package requirement now describes the v1 web-game client; the localization table stays with a game-only reason; the v0 contract requirements (entry point, definition, save slot, questions, purchases and sign-in, fake host, fake guest) are removed.

## Impact

- **Package:** `package.json` (`1.0.0-spike`, then `1.0.0`; dependencies `com.unity.nuget.newtonsoft-json`, `com.unity.services.authentication`; `com.unity.ugui` dropped with v0), `Runtime/` (new code and two WebGL `.jslib` plugins), `Testing/` (fakes rewritten), `Tests/Editor/` (new tests, pinned vectors), `README.md`, `CHANGELOG.md`, `WebGLTemplates~/google-auth/` (page for games to copy), `Tools~/` (vectors fetch, meta check), `.ci/HostProject/`, `.github/workflows/ci.yml`, `.gitignore`.
- **Consumers:** Myth Army moves from the v0 contract to v1 in its own change; Chang does not reference the SDK.
- **Contracts it follows:** Chang `web-minigames` D2, D4, D5, D7, D8 and the platform's `contracts-v1.0.0` / `vectors-v1.0.0` tags.
- **Owner steps:** Unity license secrets in GitHub; merging the PR into `main`.
