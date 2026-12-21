# 0045. Track the rules in the private repo

- **Status:** Accepted, amended by [0056](0056-public-repository-under-a-proprietary-license.md) (the repo, with the rules in its history, went public on 2026-12-21 with the author's go-ahead)
- **Date:** 2026-12-12

## Context

`RULES.md` and the player rules were gitignored until the author said they could be shared (ADR 0003), so clones had no rules, the author had to back them up by hand, and CI needed a secret to build the Rules screen (ADR 0039). The author now says the rules are mostly solid and can be added to the repo. It is private, and a new repo without the rules can be made if one is ever needed.

## Decision

- **Both files are tracked:** `RULES.md` (the master, with the author's words in its appendices) and `game/rules/player-rules.md` (what the Rules screen shows).
- **CI builds use the tracked file.** The `PLAYER_RULES_BASE64` secret and the steps that decoded it are gone; the export jobs fail if the player rules are missing.
- **One place for rules:** docs, commits and code comments may refer to rules freely, but still point to `RULES.md` rather than restating it, so there is one copy to keep right.
- **Who decides rules doesn't change:** only the author does.

This replaces ADR 0003 and 0039.

## Consequences

- Every clone, including cloud sessions and CI, has the rules, and git keeps their history.
- A rule change that affects players updates `RULES.md` and `player-rules.md` in the same commit.
- The rules are now in the git history. Making this repository public would publish them, even if the files were deleted first, so it needs the author's go-ahead or a new repository without that history.
