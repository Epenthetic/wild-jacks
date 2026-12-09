# 0022. A local model handles routine dev work; docs checks are deterministic

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

The author runs Ollama locally (Qwen 3.5 models) and wants to save Claude usage for extensive or important work. A small local model is good at completion and drafting, but unreliable at rules logic and design. The rules file must never leave the machine (ADR 0003), which a local model respects.

## Decision

- **Editor:** the Continue extension uses local Ollama models for chat, autocomplete and embeddings. Its config lives in each developer's own Continue config, not the repo.
- **Commit drafts:** `.githooks/prepare-commit-msg` runs `tools/draft_commit_msg.py`, which drafts a message from the staged diff with the local model. It only runs for a plain `git commit` (never with `-m`/`-F`, merges or amends), excludes `RULES.md`, and never blocks a commit. It can be turned off with `WILDJACKS_AI_COMMIT=0`.
- **Docs freshness:** `.githooks/pre-commit` runs `tools/check_docs.py`, a plain script (no model) that fails the commit when docs miss actions, events, phases, Round files, decision records or options.
- Hooks are enabled per clone with `git config core.hooksPath .githooks`.
- The local model never decides rules, engine logic or architecture, and never edits `RULES.md`.

## Consequences

- Stale docs are caught on every commit, including Claude's.
- A hook that needs Python or Ollama degrades to doing nothing when they're missing. CI should run `check_docs.py` too once it exists.
- A Claude skill that hands bulk text work to Ollama is deferred until there's a clear need.
