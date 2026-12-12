---
name: record-rule-answer
description: Record the Wild Jacks author's answers or new rules in RULES.md. Use whenever the author answers an open rule question, clarifies a rule, or proposes a mechanic.
---

# Record a rule answer

`RULES.md` is the one master copy of the rules, tracked in the private repo (ADR 0045). Link to it from other files instead of restating rules. The exception is `game/rules/player-rules.md`, the version players read: update it in the same commit when an answer changes what it says.

1. **Read RULES.md first.** The author may have edited it directly (for example typed answers into the Open questions list).
2. **Update the rule text** in the right section, edited for grammar and clarity only. Never change what a rule means beyond what the author said.
3. **Remove or rewrite the answered question** in "Open questions". Renumber the list.
4. **Append the author's words verbatim** as a new lettered appendix: `## Appendix X: author clarifications, round N (date)`. Note in one line which question each answer replies to if that isn't obvious, and any reading you applied (for example an obvious typo).
5. **Contradictions:** if an answer conflicts with an earlier one, follow the newest, and ask the author to confirm. Don't silently pick.
6. **Ideas, not rules:** proposed mechanics go under "Ideas under consideration (not rules yet)" until the author confirms them.
7. **Engine impact:** if the answer changes behavior, follow the `implement-rule` skill. Unsettled choices the engine needs go in Open questions under "Engine choices to confirm", with the current behavior stated.
8. Reply to the author with what changed and only the questions still blocking work.
