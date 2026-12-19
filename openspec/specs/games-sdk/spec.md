# games-sdk Specification

## Purpose

Defines the Games SDK UPM package (`com.kruchaang.games.sdk`) for Unity WebGL games that run inside the Chang host or standalone, including its package boundary, version constants and localization CSV reader.

## Requirements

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
