# 0039. Private player rules in CI builds

- **Status:** Superseded by 0045
- **Date:** 2026-12-10

## Context

The Rules screen reads `game/rules/player-rules.md`, which is gitignored because the rules are private until the author publishes them (ADR 0003, 0030). CI builds come from a fresh clone, so the APK and desktop builds showed an empty Rules screen. The author wants the rules in the game they playtest.

## Decision

- **Secret, not repo:** the file is stored base64-encoded in the repository secret `PLAYER_RULES_BASE64`. The `export` and `android` jobs (also when `release.yml` calls CI, with `secrets: inherit`) write it to `game/rules/player-rules.md` before exporting. The existing `rules/*.md` include filter packs it into the build.
- **No secret, no rules:** without the secret, the build still succeeds, warns, and the Rules screen says the rules aren't included.
- **Keeping it current:** after editing `player-rules.md`, update the secret:
  `base64 -w0 game/rules/player-rules.md | gh secret set PLAYER_RULES_BASE64`
- **Phone reading size:** on phones the Rules screen uses a 24 px font (17 on desktop) and narrower margins.

## Consequences

- Builds and release assets contain the rules. That's fine while the repository and its releases are private; making either public publishes the rules, so it needs the author's go-ahead.
- Pull requests from forks get no secrets, so their builds have no rules.
