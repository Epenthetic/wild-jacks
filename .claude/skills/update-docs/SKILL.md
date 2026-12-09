---
name: update-docs
description: Keep Wild Jacks project docs current. Use after any change that makes a decision, alters architecture, the tech stack, the game loop (phases, actions, events), GameOptions, or the roadmap, and before committing such a change.
---

# Update the project docs

Stale guides derail agentic development, so docs change in the **same commit** as the code or decision they describe.

## Checklist

1. **Decision made?** Add a record in `docs/decisions/` using the template in `docs/decisions/README.md`:
   - Next free number, kebab-case title: `NNNN-short-title.md`.
   - Never rewrite an accepted record. To change a decision, add a new record and set the old one's status to `Superseded by NNNN`.
   - Add a row to the index table in `docs/decisions/README.md`.
2. **Structure changed** (new project, folder, file of note, layer, flow)? Update `docs/architecture.md`.
3. **Tool, version, platform, CI or infrastructure changed?** Update `docs/tech-stack.md`.
4. **Phases, actions, events, results or public Round/Game queries changed?** Update `docs/game-loop-state.md`.
5. **Roadmap moved?** Update the status list in `CLAUDE.md`.
6. Bump the `_Last updated:` line of each doc you touched.
7. Run `python tools/check_docs.py` (the pre-commit hook runs it too). It catches missing actions, events, Round files, decision records and options, not prose that's gone stale.

## Rules for doc content

- No rule text in tracked docs: name mechanics, but keep values and rule details in the private `RULES.md` (see ADR 0003).
- Keep docs short and factual; link to decision records instead of repeating reasoning.
- If a doc disagrees with the code, the code wins: fix the doc.
