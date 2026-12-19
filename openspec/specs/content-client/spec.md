# content-client Specification

## Purpose

Defines how a game built with the SDK reads the published word and sentence base and the word sound files of its environment, by content version.

## Requirements

### Requirement: Manifest and base by version
The client SHALL read `<contentUrl>manifest.json` for the current content version and then `<contentUrl><contentVersion>/base.json`, and return the base with its books, sections, lessons, words (key, learn word, phonetics, translations per language, media paths) and sentences (key, translations, words with display index and modifiers). Content requests SHALL carry no token.

#### Scenario: Game reads the base
- **WHEN** a game on dev reads the base
- **THEN** it fetches `https://content.kruchaang.win/dev/manifest.json`, then the `base.json` of the version it names, and gets every word and sentence with English and Russian translations

### Requirement: One base per version in memory
The client SHALL keep the base of a content version in memory and SHALL NOT download it again for the same version during the session.

#### Scenario: Second read
- **WHEN** the game reads the base twice in one session and the manifest names the same version
- **THEN** `base.json` is downloaded once

### Requirement: Word sounds
The client SHALL load a sound by the media path from the base as an audio clip from `<contentUrl><contentVersion>/<path>`, with each path segment URL-escaped, and keep loaded clips until the game releases them.

#### Scenario: Word sound
- **WHEN** the game loads `SoundWords/Thai/Female/<Section>/<Key>.mp3` of the current version
- **THEN** it gets an audio clip of the same sound Chang plays for that word

### Requirement: Base shape
The client SHALL read the base in the shape of Chang's export, `schema` 1: media parts present only when the file exists (`media` may be empty), sound parts with an optional female and male path, and sentence word modifiers as flags. It SHALL fail with a clear error when `schema` has another value.

#### Scenario: Word without media
- **WHEN** a word in `base.json` has `"media":{}`
- **THEN** the word is returned with no image and no sounds, and the rest of the base reads normally

#### Scenario: Unknown schema
- **WHEN** `base.json` has `"schema":2`
- **THEN** reading the base fails with an error naming the schema value

### Requirement: Safe media paths
The client SHALL refuse a media path that is empty, absolute, contains a scheme or contains a `..` segment, without sending a request.

#### Scenario: Path escape
- **WHEN** the game asks for the sound `../production/manifest.json`
- **THEN** the call fails and no request is sent
