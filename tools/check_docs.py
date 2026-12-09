"""Checks that the docs still match the code. Deterministic: no model, no network.

Usage: python tools/check_docs.py        (exit code 1 when something is stale)

Checks:
- every PlayerAction, GameEvent and TurnPhase in Model.cs is named in docs/game-loop-state.md
- every Round partial file is listed in docs/architecture.md
- every decision record file is in the docs/decisions/README.md index, and every index link exists
- every `GameOptions.X` named in the docs exists in GameOptions.cs
"""

from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
MODEL = ROOT / "src/WildJacks.Core/Rules/Model.cs"
OPTIONS = ROOT / "src/WildJacks.Core/Rules/GameOptions.cs"
ROUND_DIR = ROOT / "src/WildJacks.Core/Rules/Round"
LOOP_DOC = ROOT / "docs/game-loop-state.md"
ARCH_DOC = ROOT / "docs/architecture.md"
DECISIONS = ROOT / "docs/decisions"


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def records_of(model: str, base: str) -> list[str]:
    return re.findall(rf"public sealed record (\w+)\([^)]*\)\s*:\s*{base}\b", model)


def enum_values(model: str, name: str) -> list[str]:
    body = re.search(rf"public enum {name}\s*\{{(.*?)\}}", model, re.S)
    if not body:
        return []
    lines = (re.sub(r"//.*", "", line).strip() for line in body.group(1).splitlines())
    return [line.rstrip(",") for line in lines if line and not line.startswith(("///", "["))]


def check() -> list[str]:
    problems: list[str] = []
    model, loop_doc, arch_doc = read(MODEL), read(LOOP_DOC), read(ARCH_DOC)

    for kind, names in (
        ("action", records_of(model, "PlayerAction")),
        ("event", records_of(model, "GameEvent")),
        ("phase", enum_values(model, "TurnPhase")),
    ):
        for name in names:
            if f"`{name}" not in loop_doc:
                problems.append(f"game-loop-state.md doesn't mention {kind} `{name}`")

    for partial in sorted(ROUND_DIR.glob("Round*.cs")):
        if partial.name not in arch_doc:
            problems.append(f"architecture.md doesn't list {partial.name}")

    index = read(DECISIONS / "README.md")
    for record in sorted(DECISIONS.glob("[0-9][0-9][0-9][0-9]-*.md")):
        if f"({record.name})" not in index:
            problems.append(f"decisions/README.md doesn't index {record.name}")
    for link in re.findall(r"\((\d{4}-[\w-]+\.md)\)", index):
        if not (DECISIONS / link).exists():
            problems.append(f"decisions/README.md links missing file {link}")

    options_source = read(OPTIONS)
    options = set(re.findall(r"public [\w<>?,\s]+? (\w+) \{ get; init; \}", options_source))
    options |= set(re.findall(r"public (?:static|const) [\w<>?,\s]+? (\w+)\s*(?:=|=>|\()", options_source))
    docs = [ROOT / "CLAUDE.md", *sorted((ROOT / "docs").rglob("*.md"))]
    for doc in docs:
        for name in set(re.findall(r"GameOptions\.(\w+)", read(doc))):
            if name not in options and name not in ("Standard", "Quick", "Long", "Custom", "cs"):
                problems.append(f"{doc.relative_to(ROOT).as_posix()} names unknown GameOptions.{name}")

    return problems


def main() -> int:
    problems = check()
    for problem in problems:
        print(f"stale docs: {problem}")
    if problems:
        print("Fix the docs (see the update-docs skill), or commit with --no-verify if this is a false alarm.")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
