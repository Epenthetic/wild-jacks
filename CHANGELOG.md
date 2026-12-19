# Changelog

Notable changes to Wild Jacks (working title Lock & Slam), one line each, linked to their decision record. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/); release sections match the `v0.1.0-rcN` tags.

## [Unreleased]

### Security

- CI's token is read-only; in a release run only the `release` job can write ([ADR 0049](docs/decisions/0049-security-baseline-follow-up.md)).
- A tag build without the Android signing key fails instead of signing with a throwaway key ([ADR 0049](docs/decisions/0049-security-baseline-follow-up.md)).

### Added

- Tests for the hidden-information gate: every rejected action leaves the round unchanged, actions for another seat are refused, and an inspected play stops showing on forfeit or once it leaves the reviewable plays ([ADR 0049](docs/decisions/0049-security-baseline-follow-up.md)).
