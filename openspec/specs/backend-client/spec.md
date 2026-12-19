# backend-client Specification

## Purpose

Defines how a game built with the SDK calls the KruChaang backend API v1 for the player, learning progress, game saves and entitlements, and how it handles retries and errors.

## Requirements

### Requirement: Authenticated JSON requests
Every player call SHALL go to the session's backend URL with `Authorization: Bearer <token>` and JSON bodies, through `UnityWebRequest` so it works in a WebGL build. The client SHALL log only the method, the path and the status, never the token or a body.

#### Scenario: Read the player
- **WHEN** the game calls the player read on dev
- **THEN** `GET https://dev-api.kruchaang.win/v1/me` is sent with the bearer token and the game gets the player id, environment and sign-in provider

#### Scenario: Log line
- **WHEN** a call returns 200
- **THEN** the log has the method, path and status and no token

### Requirement: Progress read
The client SHALL read all logs of a learn language with `GET /v1/me/progress/{lang}` and return the word logs and sentence logs with their key, mark, success sequence, time of the last answer and recent answers. The language SHALL be escaped in the path.

#### Scenario: Thai progress
- **WHEN** the game reads the progress of `Thai`
- **THEN** it gets every Thai word and sentence log the player has, from Chang and from games

### Requirement: Changed-log write
The client SHALL write only changed logs with `POST /v1/me/progress/{lang}` (`{words, sentences}`) and return the merged logs of those keys that the backend answers.

#### Scenario: One answered word
- **WHEN** the game posts the log of one word after an answer
- **THEN** the body holds that one log and the game gets the merged log of that key back

### Requirement: Game save with revision
The client SHALL read the game's save with `GET /v1/me/games/{gameId}/save` as a revision and an opaque JSON value (revision 0 and no value when none exists), and write it with `PUT` naming the base revision. A 409 SHALL be returned as a conflict carrying the current revision and value, not as an error.

#### Scenario: Save and read back
- **WHEN** the game writes `{"wave":3}` on revision 0 and reads the save
- **THEN** it gets a revision above 0 and the same JSON value

#### Scenario: Stale save
- **WHEN** the game writes with a revision that another device already replaced
- **THEN** it gets a conflict with the current revision and value, and decides what to keep

### Requirement: Entitlements read
The client SHALL read the player's owned product ids with `GET /v1/me/entitlements`.

#### Scenario: Owned product
- **WHEN** the player owns `mytharmy.full`
- **THEN** the entitlements read lists `mytharmy.full`

### Requirement: Retries
The client SHALL retry a call up to 3 times after a 429, a 5xx or a network error, waiting the `Retry-After` seconds when given and 1, 2, then 4 seconds otherwise, using real time so a paused game still retries. Other statuses SHALL NOT be retried.

#### Scenario: Rate limited once
- **WHEN** the first attempt gets 429 with `Retry-After: 2` and the second gets 200
- **THEN** the call succeeds after waiting 2 seconds

#### Scenario: Server down
- **WHEN** every attempt gets 503
- **THEN** the call fails after 4 attempts with the last status

### Requirement: Unauthorized and errors
On 401 the client SHALL ask the session for a refreshed token once and retry; a second 401 SHALL fail the call as unauthorized and tell the session. Any other failure SHALL fail with the status and the error body's `code` and `message`.

#### Scenario: Expired token
- **WHEN** a call gets 401 and the retry with a refreshed token gets 200
- **THEN** the call succeeds

#### Scenario: Save too large
- **WHEN** a save write gets 413 with `{"code":"too-large","message":"…"}`
- **THEN** the call fails with status 413 and code `too-large`
