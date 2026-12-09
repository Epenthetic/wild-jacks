# 0010. Open rule questions stay switchable

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

Building the engine surfaces situations the rules don't cover, and the author's answers sometimes refine earlier ones.

## Decision

Every tunable rule value lives in `GameOptions`. When the engine needs a decision the rules don't make, implement the most natural behavior, keep it easy to switch (an option or a single isolated spot), and add it to RULES.md's Open questions. Missing values for unsupported setups fail loudly (e.g. deal limits for 5+ players).

## Consequences

- The author's answers are cheap to apply.
- `GameOptions` grows; keep it documented.
