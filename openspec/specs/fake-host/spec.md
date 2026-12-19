# fake-host Specification

## Purpose

Defines the fakes that let a game built with the SDK run in the Editor and in tests without Chang and without the real backend.

## Requirements

### Requirement: Fake protocol host
The testing assembly SHALL provide a fake host that speaks protocol 1 with the SDK in memory: it answers `ready` with a configurable `launch`, answers `auth.refresh` with a configurable token, answers `purchase.request` with a configured result per product, can send `pause`, `resume` and `back`, and records every message type, exit reason, purchase request and sign-in request it receives.

#### Scenario: Hosted run in the Editor
- **WHEN** a game's development scene starts the host bridge on the fake host's transport
- **THEN** the bridge reports hosted with the fake launch values and the game runs as if Chang opened it

#### Scenario: Exit recorded
- **WHEN** the game exits with the reason `player`
- **THEN** the fake host has recorded one exit with that reason

### Requirement: Silent fake host
The fake host SHALL be able to stay silent on `ready`, so a test sees the bridge fall back to standalone after the launch wait.

#### Scenario: No launch
- **WHEN** a test starts the bridge on a silent fake host and advances the clock by 5 seconds
- **THEN** the bridge reports standalone

### Requirement: Fake backend
The testing assembly SHALL provide an in-memory backend behind the SDK's HTTP seam that serves the API v1 calls the SDK makes: the player, progress read and changed-log write, game saves with revisions and conflicts, and entitlements that tests can grant and revoke. It SHALL answer 401 to a call without the expected token and SHALL be able to fail the next call with a given status.

#### Scenario: Purchase in the Editor
- **WHEN** the fake host is set to answer `success` for `mytharmy.full` and grants it in the fake backend
- **THEN** after the purchase the game's entitlements read lists `mytharmy.full`

#### Scenario: Save conflict
- **WHEN** a test writes a save twice with the same base revision
- **THEN** the second write returns a conflict with the first write's revision and value

### Requirement: Fake standalone sign-in
The testing assembly SHALL provide a fake of the standalone sign-in that can be set to have a cached session or not, to sign in as a guest or with Google, to report a Google account already used by another player, and to cancel the Google popup.

#### Scenario: Guest in a test
- **WHEN** a test signs in as a guest through the fake
- **THEN** the session is a signed-in guest with a fake player id

### Requirement: Fakes stay out of release builds
The testing assembly SHALL compile only in the Editor or when the scripting define `KRUCHAANG_GAMES_FAKE_HOST` is set.

#### Scenario: Release WebGL build
- **WHEN** a game builds for WebGL without the define
- **THEN** the build contains no fake host or fake backend type
