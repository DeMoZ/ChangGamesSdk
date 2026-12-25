# Spec Delta

## MODIFIED Requirements

### Requirement: Contract package
The SDK SHALL be a UPM package (`com.kruchaang.games.sdk`) consumable by git URL with a version tag, for Unity games built for WebGL that run inside the Chang host or standalone. It SHALL depend only on Unity packages and SHALL expose its major and minor version and the host protocol version it speaks as constants.

#### Scenario: Consumed by a game
- **WHEN** a Unity project lists the SDK git URL with the tag `v1.0.0` in its package manifest
- **THEN** the project compiles code that uses the host bridge, the player session, the backend and content clients and the learning rules, without any reference to Chang and without any v0 contract type

#### Scenario: Protocol constant
- **WHEN** a game reads the SDK's protocol version constant
- **THEN** it is 1, the value the game sends in `ready`

### Requirement: Localization table
The SDK SHALL include a reader for a game's localization CSV with the columns of the Chang sheets (`Key`, then one column per language named like Chang's language names, English first), so a game reads its own texts the way Chang reads its sheets. It SHALL return the text in a given language, else English, else nothing, and SHALL handle quoted fields with commas, quotes and line breaks.

#### Scenario: Quoted text
- **WHEN** the table has a Russian text with a comma and quotes inside a quoted field
- **THEN** the reader returns the text without the CSV quoting

#### Scenario: Language column missing
- **WHEN** a text is asked in a language that has no column or an empty cell
- **THEN** the English text is returned

## REMOVED Requirements

### Requirement: Game entry point
**Reason**: Games are no longer started inside Chang's Unity player; a web game starts itself and learns about its host from the URL fragment and protocol 1 (`launch`, `pause`, `resume`, `exit`).
**Migration**: Remove the `IMinigame` implementation; create the host bridge at startup, wait for its result, react to its pause and resume events and call its exit (capability `host-bridge`).

### Requirement: Game description
**Reason**: Chang lists games from the backend's games catalog (id, icon URL, titles, URL), not from a `MinigameDefinition` asset in the game package.
**Migration**: Delete the `MinigameDefinition` asset; the game's catalog entry is added in KruChaangPlatform's `catalog/dev.json` and `catalog/production.json`.

### Requirement: Save slot contract
**Reason**: Game saves live on the backend with a revision number instead of a host-kept slot.
**Migration**: Read and write the save through the backend client's game save calls with the revision and handle a conflict (capability `backend-client`).

### Requirement: Question contract
**Reason**: Chang no longer asks questions for a game; each game shows its own question panel fed by the content base and writes answers as progress logs.
**Migration**: Port the question panel into the game, read words and sentences with the content client, apply answers with the learning rules and write changed logs with the backend client.

### Requirement: Purchase and sign-in contract
**Reason**: Ownership is read from the backend's entitlements, and purchase and sign-in go to the host as protocol 1 requests.
**Migration**: Read owned products with the backend client; ask the host with the purchase and sign-in requests of the host bridge and re-read entitlements after a success (capabilities `host-bridge`, `backend-client`).

### Requirement: Fake host
**Reason**: The in-process fake of `IGameHost` and its services has no v1 counterpart; a game is now tested against a fake protocol host and a fake backend.
**Migration**: Use the fake host and the fake backend of the testing assembly (capability `fake-host`).

### Requirement: Fake guest and sign-in
**Reason**: Guest state comes from the launch message or from the standalone sign-in; the v0 fake player context is gone.
**Migration**: Set the guest flag in the fake host's launch payload, or use the fake standalone sign-in (capability `fake-host`).
