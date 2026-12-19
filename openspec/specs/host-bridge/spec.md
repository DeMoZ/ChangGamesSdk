# host-bridge Specification

## Purpose

Defines how a Unity WebGL game built with the SDK detects whether Chang hosts it and speaks protocol 1 with the host over window messages, the Android WebView bridge or the navigation fragment.

## Requirements

### Requirement: Hosting mode from the URL fragment
At startup the SDK SHALL read the page's URL fragment once and choose a mode: bridge mode for `host=chang` with `v=1` and no token; navigate mode for `host=chang` with `v=1`, a `token` and an `env`; standalone for anything else, including another `v`. Fragment values SHALL be percent-decoded.

#### Scenario: Opened from Chang in an iframe or WebView
- **WHEN** the game page is opened as `https://dev-mytharmy.kruchaang.win/#host=chang&v=1`
- **THEN** the SDK is in bridge mode and starts the launch handshake

#### Scenario: Opened by URL
- **WHEN** the game page is opened with no fragment
- **THEN** the SDK reports standalone at once and sends no message

#### Scenario: Other protocol version
- **WHEN** the fragment is `#host=chang&v=2`
- **THEN** the SDK reports standalone

### Requirement: Message envelope
Every message the SDK sends SHALL be an envelope object `{"v":1,"type":…,"id":…,"payload":{…}}`, with `id` only on requests and `payload` always an object. The SDK SHALL accept an incoming message SHALL ignore one that is not a JSON object or has no `type`, and SHALL treat a missing `payload` as an empty object and ignore unknown fields.

#### Scenario: Ready message
- **WHEN** the SDK sends `ready`
- **THEN** the host receives `{"v":1,"type":"ready","payload":{"protocol":1}}` with no `id`

#### Scenario: Not JSON
- **WHEN** a message with the text `hello` arrives from the host
- **THEN** it is ignored and the game keeps running

### Requirement: Wire form per channel
On the window channel the SDK SHALL post each envelope to `window.parent` as a structured object; on the `changHost` channel it SHALL pass it to `changHost.postMessage` as JSON text. On either channel the SDK SHALL accept an incoming envelope as a structured object or as JSON text.

#### Scenario: Object from the window host
- **WHEN** the host posts the `launch` envelope to the game as a structured object
- **THEN** the SDK reads it the same as the JSON text of that envelope

#### Scenario: Send on the Android channel
- **WHEN** the page has `window.changHost` and the SDK sends `ready`
- **THEN** `changHost.postMessage` receives the JSON text of the envelope

### Requirement: Host origin allowlist
On the window channel the SDK SHALL accept a message only when it comes from `window.parent` and its origin is exactly one of the allowed host origins: `https://kruchaang.win`, `https://www.kruchaang.win`, `https://staging.kruchaang.win`, `https://dev.kruchaang.win`, plus any extra origins the game configures for its development builds. Once `launch` is accepted, only its origin SHALL be accepted and addressed.

#### Scenario: Foreign origin
- **WHEN** a `launch` arrives from `https://evil.example` or from `https://kruchaang.win.evil.example`
- **THEN** it is ignored and the SDK keeps waiting

#### Scenario: Plain http
- **WHEN** a `launch` arrives from `http://kruchaang.win`
- **THEN** it is ignored

#### Scenario: Not the parent window
- **WHEN** a message with an allowed origin comes from a window other than the parent
- **THEN** it is ignored

#### Scenario: Locked after launch
- **WHEN** `launch` came from `https://dev.kruchaang.win` and a later `pause` comes from `https://kruchaang.win`
- **THEN** the `pause` is ignored, and every message the game sends goes only to `https://dev.kruchaang.win`

### Requirement: Ready addressed without knowing the host
Before `launch`, the SDK SHALL post `ready` once to each allowed host origin as the target origin, so the browser delivers it only to the parent whose origin matches, and SHALL never post with the target origin `*`.

#### Scenario: Ready to the matching parent
- **WHEN** a game in bridge mode inside `https://staging.kruchaang.win` starts
- **THEN** the parent receives exactly one `ready`, and no message is posted with the target `*`

### Requirement: Android WebView channel
When the page has a `window.changHost` object, the SDK SHALL send every message with `changHost.postMessage` as JSON text, SHALL receive messages only from `changHost.onmessage`, and SHALL ignore window `message` events.

#### Scenario: Game in Chang's Android WebView
- **WHEN** the game starts in bridge mode with `window.changHost` present
- **THEN** `ready` goes once through `changHost.postMessage`, and the `launch` that arrives through `changHost.onmessage` is accepted

#### Scenario: Window message in the WebView
- **WHEN** a window `message` event arrives while `changHost` is present
- **THEN** it is ignored

### Requirement: Launch wait
In bridge mode the SDK SHALL send `ready`, wait up to 5 seconds of real time for a valid `launch`, and report hosted with the launch values when it comes, or standalone when it does not. A `launch` without a token, with an `env` other than `dev`, `staging` or `production`, or without https `apiUrl` and `contentUrl` SHALL be ignored. A second `launch`, or one after the wait ended, SHALL be ignored.

#### Scenario: Launch within the wait
- **WHEN** the host answers `ready` with a valid `launch` after 1 second
- **THEN** the SDK reports hosted with the token, environment, API and content URLs, UI and learn languages, platform, safe area, muted and guest flags of the launch

#### Scenario: No host answers
- **WHEN** no valid `launch` arrives within 5 seconds
- **THEN** the SDK reports standalone, and a `launch` that arrives later is ignored

#### Scenario: Game time is paused
- **WHEN** the game sets its time scale to 0 while waiting
- **THEN** the wait still ends after 5 seconds of real time

### Requirement: Navigate mode
In navigate mode the SDK SHALL take the token and environment from the fragment, remove the fragment from the address and the history entry before the game's first frame, and report hosted without sending `ready`. Its exit SHALL go to the fragment's `return` URL when that URL's origin is an allowed host origin, else to the Chang site of the environment with `#games`.

#### Scenario: Fragment cleared
- **WHEN** the game is opened with `#host=chang&v=1&token=…&env=dev&return=https%3A%2F%2Fdev.kruchaang.win%2F%23games`
- **THEN** the address bar and the history entry contain no fragment after the first frame, and exit navigates the tab to `https://dev.kruchaang.win/#games`

#### Scenario: Return outside the allowlist
- **WHEN** the `return` value is `https://evil.example/`
- **THEN** exit navigates to the Chang site of the fragment's environment with `#games`

### Requirement: Requests and replies
A request SHALL carry a request id unique within the page session; its reply SHALL be the reply type with the same `id`, or an `error` whose `payload.replyTo` is that id. Replies SHALL be matched by id in any order. A reply with an unknown id SHALL be ignored; a reply of the wrong type SHALL fail the request. `auth.refresh` SHALL fail after 10 seconds without a reply.

#### Scenario: Token refresh
- **WHEN** the game asks for a new token and the host answers `auth.token` with the request's id
- **THEN** the game gets the new token

#### Scenario: Replies out of order
- **WHEN** two requests are pending and the host answers the second before the first
- **THEN** each reply completes its own request

#### Scenario: Error reply
- **WHEN** the host answers a pending request with `error` and `replyTo` set to its id
- **THEN** that request fails with the error's code and message

#### Scenario: No reply
- **WHEN** the host does not answer `auth.refresh` within 10 seconds
- **THEN** the request fails with a timeout

### Requirement: Unknown types and versions
The SDK SHALL ignore an incoming message whose type it does not know or whose `v` is not 1. When such a message has an `id`, the SDK SHALL answer it with an `error` whose `replyTo` is that id and whose code is `unknown-type` or `unsupported-version`.

#### Scenario: Unknown type
- **WHEN** the game receives `{"v":1,"type":"theme.changed","payload":{}}`
- **THEN** it ignores it and keeps running

#### Scenario: Unknown request
- **WHEN** the game receives an unknown type with `"id":"h7"`
- **THEN** it answers `error` with `replyTo` `h7` and code `unknown-type`

#### Scenario: Wrong version
- **WHEN** the game receives `{"v":2,"type":"pause","payload":{}}`
- **THEN** the game is not paused

### Requirement: Back from the host
While hosted, the SDK SHALL raise a back event when the host sends `back`, so the game can show its own exit control or confirmation or exit. When the game has no handler for the back event, the SDK SHALL send `exit` with the reason `back` at once. A `back` before `launch` SHALL be ignored.

#### Scenario: Game handles Back
- **WHEN** the host sends `back` and the game handles the back event
- **THEN** the game shows its exit confirmation and nothing is sent until the player chooses

#### Scenario: Game ignores Back
- **WHEN** the host sends `back` and the game has no handler for the back event
- **THEN** the host receives `exit` with `{"reason":"back"}`

### Requirement: Pause, resume and exit
While hosted, the SDK SHALL raise a pause event on `pause` and a resume event on `resume`, and SHALL send `exit` with an optional reason when the game exits. In standalone mode exit SHALL send nothing and report that there is no host.

#### Scenario: Pause from the host
- **WHEN** the host sends `pause` and later `resume`
- **THEN** the game receives the pause event and then the resume event

#### Scenario: Exit while hosted
- **WHEN** the hosted game exits with the reason `player`
- **THEN** the host receives `exit` with `{"reason":"player"}`

### Requirement: Purchase and sign-in requests
While hosted, the SDK SHALL send `purchase.request` with the product id and return the `purchase.result` value as one of success, cancelled, failed, not available or sign-in needed; an unknown value or no reply within 300 seconds SHALL be failed. It SHALL send `signin.request` when asked. Standalone, a purchase SHALL return not available and a sign-in request SHALL send nothing.

#### Scenario: Purchase result
- **WHEN** the hosted game asks to buy `mytharmy.full` and the host answers `purchase.result` with `signin-needed`
- **THEN** the game gets the sign-in-needed result

#### Scenario: Standalone purchase
- **WHEN** a standalone game asks to buy a product
- **THEN** it gets not available and no message is sent

### Requirement: Tokens stay in memory and out of logs
The SDK SHALL keep a host token only in memory, SHALL NOT write it to PlayerPrefs, browser storage or the address, and SHALL log only message types and request ids, never payloads.

#### Scenario: Debug log
- **WHEN** a development build logs the protocol traffic of a launch and a token refresh
- **THEN** the log has the types `ready`, `launch`, `auth.refresh`, `auth.token` and no token text
