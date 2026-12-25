# learning-rules Specification

## Purpose

Defines the learning rules a game built with the SDK applies to the player's answers, kept equal to Chang's and the backend's rules by the platform's shared test vectors.

## Requirements

### Requirement: Rules a game applies
The SDK SHALL provide the deterministic learning rules a game needs to record answers like Chang: the mark and success sequence change of a word or sentence log per question kind, hint and result; the log update with the log limit; the hidden words of a sentence by its mark; and the sentence answer check with the misplaced words.

#### Scenario: Wrong sentence answer
- **WHEN** a game applies a wrong sentence answer with misplaced words
- **THEN** the sentence mark and the marks of the misplaced words and of the expected words change as Chang changes them

#### Scenario: Log limit
- **WHEN** an answer is added to a log that already holds the limit of recent answers
- **THEN** the oldest answer is dropped

### Requirement: Pinned vectors pass
The package tests SHALL run every case of the vector files for these rules (`mark-update`, `log-append`, `sentence-hidden-words`, `sentence-check`) from the platform tag the SDK pins, starting with `vectors-v1.0.0`, and fail on any mismatch. The vector files and the pinned tag SHALL be committed in the package so CI needs no access to the platform repo.

#### Scenario: CI run
- **WHEN** the EditMode tests run in CI
- **THEN** every case of the four pinned vector files passes, each reported as its own test named by the case id

#### Scenario: New vectors release
- **WHEN** the pinned tag is moved to a vectors release that changes a rule
- **THEN** the cases of that rule fail until the SDK follows it
