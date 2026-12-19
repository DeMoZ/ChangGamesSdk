# sdk-release Specification

## Purpose

Defines how the SDK package is checked and released: tests in CI, complete Unity metadata, a WebGL build check, semantic versions and tags that are created only on a green build.

## Requirements

### Requirement: EditMode tests in CI
A GitHub Actions workflow SHALL run all of the package's EditMode tests in a Unity editor of the package's Unity version on every push to any branch, on every pull request into `main` and on every `v*` tag, and SHALL fail when a test fails or none ran. The tests SHALL need no network and no secret other than the Unity license.

#### Scenario: Failing test
- **WHEN** a commit breaks a host bridge parsing test and is pushed
- **THEN** the workflow run for that commit fails and names the failing test

### Requirement: Complete Unity metadata
Every file and folder of the package that Unity imports SHALL have a committed `.meta` file with a unique GUID, and no `.meta` SHALL be left without its file or folder. CI SHALL fail when either rule is broken. Folders whose names start with `.` or end with `~` are not imported and have no `.meta`.

#### Scenario: Missing meta
- **WHEN** a commit adds `Runtime/Protocol/ProtocolCodec.cs` without its `.meta`
- **THEN** the CI meta check fails and names the file

### Requirement: WebGL build check
CI SHALL build a small scene that uses the SDK's public API for WebGL, so the `.jslib` plugins and IL2CPP code stripping are checked before a release.

#### Scenario: Broken plugin
- **WHEN** a `.jslib` change has a syntax error
- **THEN** the WebGL build job fails

### Requirement: Versions and tags
The package version SHALL follow semantic versioning with a breaking change raising the major version, the `package.json` version SHALL equal the tag without its `v`, and every version SHALL have a CHANGELOG entry. A tag SHALL be created only on a commit whose CI run is green. The bridge spike SHALL be released as `1.0.0-spike` (tag `v1.0.0-spike`) and the full client as `1.0.0` (tag `v1.0.0`).

#### Scenario: Spike tag
- **WHEN** a game project lists `https://github.com/DeMoZ/ChangGamesSdk.git#v1.0.0-spike`
- **THEN** the package resolves with version `1.0.0-spike` and the CI run of the tagged commit is green
