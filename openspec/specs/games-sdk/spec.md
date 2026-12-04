# games-sdk Specification

## Purpose

Defines the minigame SDK: the small package that is the only contract between Chang (the host) and a minigame, and the fake host that lets a minigame run and be tested without Chang.

## Requirements

### Requirement: Contract package
The SDK SHALL be a UPM package (`com.kruchaang.games.sdk`) with no dependency other than Unity's uGUI package, consumable by git URL with a version tag. It SHALL define the game entry point (`IMinigame`), the game description asset (`MinigameDefinition`), the host (`IGameHost`) and its services: player context, save slot, question service and session, entitlements, localization, audio and theme, together with their data types. It SHALL expose its major and minor version as constants.

#### Scenario: Consumed by a game
- **WHEN** a Unity project lists the SDK git URL with a tag in its package manifest
- **THEN** the project compiles code that implements `IMinigame` and uses `IGameHost` without any reference to Chang

### Requirement: Game entry point
A game SHALL be started by the host calling `Launch` with the host and the screen root to draw in, told about pause and resume with `SetPaused`, and stopped with `End`. A game SHALL leave by calling the host's `RequestExit`. `RequestExit` SHALL end the game exactly once: the host closes the open question session, calls the game's `End` once, flushes the save and raises its exit; a second `RequestExit`, a `RequestExit` after `End`, or a `RequestExit` from inside the game's `End` or a session's closed handler SHALL NOT end the game again.

#### Scenario: Lifecycle
- **WHEN** a host launches a game, pauses it, resumes it and the game requests exit
- **THEN** the game receives `Launch`, `SetPaused(true)`, `SetPaused(false)` and then `End`, in this order

#### Scenario: Exit ends the game once
- **WHEN** a game with an open question session calls `RequestExit` twice
- **THEN** the session is closed, the game receives `End` once, the save is flushed once and the exit is raised once

### Requirement: Game description
A `MinigameDefinition` asset SHALL describe a game for the host: id, title and description keys with English fallbacks, icon, the game's localization table (a CSV text asset), the Addressables address of the entry prefab, and whether it needs played words.

#### Scenario: Catalog entry
- **WHEN** a host reads a game's definition
- **THEN** it can show the game's card and load its entry prefab without loading any other game asset

### Requirement: Save slot contract
A game SHALL load and store one save slot made of a format version, a merge rank and an opaque text, and SHALL be able to ask the host to write it at once. The host SHALL never need to read the text. `Load` SHALL never return null: it returns an empty slot when nothing was stored, and a copy of the stored data otherwise, so changing a loaded or stored slot does not change what the host keeps.

#### Scenario: Round trip
- **WHEN** a game stores a slot, changes that slot object and later loads
- **THEN** it gets the version, merge rank and text it stored, not the changed ones

#### Scenario: Nothing stored
- **WHEN** a game loads the slot before anything was stored
- **THEN** it gets an empty slot, not null

### Requirement: Question contract
A game SHALL ask questions by a preset and a screen area and get a session that reports each checked answer (right or wrong, and the question kind) and its closing, and that the game can close. A game SHALL be able to ask whether a preset can be asked now and why not. `Open` SHALL return null and show nothing for a preset that is not available.

#### Scenario: Session events
- **WHEN** a game opens a session and the player answers twice and closes the panel
- **THEN** the game receives two answer events and then one closed event

#### Scenario: Unavailable preset
- **WHEN** a game opens a session for a preset whose availability is not `Available`
- **THEN** `Open` returns null

### Requirement: Purchase and sign-in contract
A game SHALL be able to ask the host whether a product is unlocked, get the product's price text, whether it can be bought and whether the player must sign in first, start a purchase and get its result (success, cancelled, failed, not available, sign-in needed), and be told when an unlock changes. A purchase by a guest SHALL return the sign-in-needed result, and a purchase of a product that cannot be bought SHALL return the not-available result; neither grants the product. `IGameHost` SHALL offer a sign-in request that a game calls for a guest who wants to buy: for a guest the host ends the game through the exit path and then shows sign-in, without relaunching the game; for a signed-in player it does nothing.

#### Scenario: Guest is asked to sign in
- **WHEN** a game reads a product while the player is a guest
- **THEN** the product says that sign-in is needed, and a purchase returns the sign-in-needed result and does not grant the product

#### Scenario: Product not purchasable
- **WHEN** a signed-in player buys a product that cannot be bought
- **THEN** the purchase returns the not-available result and does not grant the product

### Requirement: Localization table
The SDK SHALL include a reader for a game's localization CSV with the columns of the host's sheets (`Key`, then one column per language named like the host's language names, English first), so the host and the fake host read a game's texts the same way. It SHALL return the text in a given language, else English, else nothing, and SHALL handle quoted fields with commas, quotes and line breaks.

#### Scenario: Quoted text
- **WHEN** the table has a Russian text with a comma and quotes inside a quoted field
- **THEN** the reader returns the text without the CSV quoting

#### Scenario: Language column missing
- **WHEN** a text is asked in a language that has no column or an empty cell
- **THEN** the English text is returned

### Requirement: Fake host
The SDK SHALL include a separate testing assembly with a fake host whose services work in memory: a save slot, a question service with a simple panel offering "Right" and "Wrong" buttons that can also be answered from test code, entitlements that can be granted, revoked and made purchasable or not, localization that returns the text of a given localization table or else the fallback, audio and a default theme.

#### Scenario: Standalone game
- **WHEN** a game's development scene launches the game with the fake host
- **THEN** the game runs, questions can be answered with the fake panel, and purchases and saves work in memory

#### Scenario: Scripted answers in a test
- **WHEN** an EditMode test opens a session on the fake question service and answers it right from code
- **THEN** the session raises one correct answer event

### Requirement: Fake guest and sign-in
The fake host SHALL have a player context that can be set to a guest or a signed-in player; its entitlements SHALL report that sign-in is needed while the player is a guest. For a guest its sign-in request SHALL end the game through the exit path first, then turn the guest into a signed-in player and raise a sign-in event observable by tests; for a signed-in player it SHALL do nothing.

#### Scenario: Fake sign-in
- **WHEN** a test sets the fake player to a guest and the game requests sign-in
- **THEN** the game receives `End` once, the exit is raised, then the fake host raises its sign-in event, and the product no longer reports that sign-in is needed

#### Scenario: Sign-in when signed in
- **WHEN** a signed-in player's game requests sign-in
- **THEN** the game is not ended and neither the exit nor the sign-in event is raised
