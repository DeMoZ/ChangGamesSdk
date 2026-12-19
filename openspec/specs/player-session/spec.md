# player-session Specification

## Purpose

Defines who the player is inside a game built with the SDK and which access token, environment, backend URL and content URL the game uses, whether Chang hosts it or it runs standalone.

## Requirements

### Requirement: Hosted session uses the host token
When the host bridge reports hosted, the session SHALL use the host's token, environment, backend URL, content URL and guest flag, and SHALL show no login. In navigate mode the backend and content URLs SHALL come from the environment table: `dev` → `https://dev-api.kruchaang.win`, `staging` and `production` → `https://api.kruchaang.win`; content `https://content.kruchaang.win/<env>/`.

#### Scenario: Same player as in Chang
- **WHEN** Chang launches the game with a signed-in player's token
- **THEN** the game's `GET /v1/me` returns the same player id Chang has, and no login screen is shown

#### Scenario: Navigate on staging
- **WHEN** the game is opened in navigate mode with `env=staging`
- **THEN** it calls `https://api.kruchaang.win` and reads content from `https://content.kruchaang.win/staging/`

### Requirement: Host token freshness
Before a backend call, a bridge-mode session SHALL ask the host for a new token with `auth.refresh` when the token's `exp` claim is less than 5 minutes away or cannot be read. A navigate-mode session SHALL instead raise a token-expiring event, and SHALL offer a return to the host's `return` URL with only its fragment replaced by `#game=<gameId>`, adding no query string.

#### Scenario: Token about to expire
- **WHEN** a hosted game calls the backend 3 minutes before its token expires
- **THEN** it first sends `auth.refresh` and uses the token from `auth.token`

#### Scenario: Fresh token
- **WHEN** the token expires in 50 minutes
- **THEN** no `auth.refresh` is sent

#### Scenario: Navigate token running out
- **WHEN** a navigate-mode token has 4 minutes left and the game asks to return for a new token
- **THEN** the tab goes to the return URL with the fragment `#game=mytharmy`

#### Scenario: Return URL fragment replaced
- **WHEN** the return URL is `https://dev.kruchaang.win/#games` and the game returns for a new token
- **THEN** the tab goes to `https://dev.kruchaang.win/#game=mytharmy`, with no query string added

### Requirement: Rejected host token
When the backend answers 401 to a host token, and again after one refresh, the session SHALL drop the host token and switch to the standalone sign-in, so the game shows its own login.

#### Scenario: Token rejected
- **WHEN** the backend answers 401 to the launch token and to the refreshed token
- **THEN** the session reports that sign-in is needed and the game shows its login

### Requirement: Standalone environment from the hostname
A standalone session SHALL pick the Unity environment from the page hostname: `dev` when the first label starts with `dev-`, or for `localhost` and `127.0.0.1`; `production` otherwise. The backend and content URLs SHALL follow the environment table. In the Editor the environment SHALL be the one the game configures, `dev` by default.

#### Scenario: Dev game site
- **WHEN** the game runs standalone on `dev-mytharmy.kruchaang.win`
- **THEN** it signs in to the Unity environment `dev` and calls `https://dev-api.kruchaang.win`

#### Scenario: Production game site
- **WHEN** the game runs standalone on `mytharmy.kruchaang.win`
- **THEN** it signs in to the Unity environment `production` and calls `https://api.kruchaang.win`

### Requirement: Standalone sign-in
A standalone session SHALL sign in to the Chang Unity project with the Unity Authentication SDK: it SHALL restore a cached session without a login screen, and otherwise report that sign-in is needed and offer Google sign-in (a Google ID token from a popup for the Web client the game configures) and guest sign-in.

#### Scenario: Same Google account as in Chang
- **WHEN** a player opens the game by URL and signs in with the Google account they use in Chang
- **THEN** the session's player id equals their Chang player id

#### Scenario: Returning player
- **WHEN** a player who signed in before reloads the game page
- **THEN** the session signs in from the cached session and no login screen is shown

#### Scenario: Popup closed
- **WHEN** the player closes the Google popup without choosing an account
- **THEN** sign-in is still needed and no error is reported

### Requirement: Guest continues with Google
For a standalone guest, Continue with Google SHALL link the Google identity to the guest, keeping the player id. When another player already has that Google account, the session SHALL sign out the guest and sign in as that player; the guest's progress is not merged.

#### Scenario: New Google identity
- **WHEN** a guest continues with a Google account no player has
- **THEN** the player id stays the same and the player is no longer a guest

#### Scenario: Google account already used
- **WHEN** a guest continues with the Google account of an existing Chang player
- **THEN** the session becomes that existing player

### Requirement: Purchase confirmed by entitlements
The session's purchase SHALL send the host's purchase request and, after a success result, read the entitlements from the backend; it SHALL report the product as owned only when the backend lists it.

#### Scenario: Success then check
- **WHEN** a game receives `success` for `mytharmy.full`
- **THEN** it reads the entitlements and reports `mytharmy.full` as owned only if the backend lists it

#### Scenario: Success not yet in the ledger
- **WHEN** the host answers `success` but the entitlements read does not list the product
- **THEN** the purchase reports the product as not owned

### Requirement: Sign out
A standalone session SHALL sign out by clearing the cached Unity session, after which sign-in is needed. A hosted session SHALL NOT sign out; the game asks the host with a sign-in request instead.

#### Scenario: Sign out on the web
- **WHEN** a standalone player signs out and reloads the page
- **THEN** the game shows its login
