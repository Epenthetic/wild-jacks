"""Drafts a commit message from the staged diff using the local Ollama model.

Called by .githooks/prepare-commit-msg. Only runs for a plain `git commit` (no -m/-F, not a merge
or amend). It never blocks a commit: if Ollama is busy, missing or slow, it quietly does nothing.

Environment:
  WILDJACKS_AI_COMMIT=0          turn it off
  WILDJACKS_AI_MODEL=qwen3.5:9b  model to use
  OLLAMA_HOST=http://localhost:11434
  WILDJACKS_AI_TIMEOUT=90        seconds before giving up
"""

from __future__ import annotations

import json
import os
import subprocess
import sys
import urllib.request

MAX_DIFF_CHARS = 12_000

PROMPT = """You write git commit messages for a C# card game project.

Write a message for the staged changes below:
- First line: imperative summary, at most 72 characters, no trailing period.
- Blank line, then 2-5 short "- " bullets on what changed and why.
- Name code and docs (classes, actions, options, ADR numbers). Never describe or quote game rules.
- Output only the message, no preamble, no code fences.

Staged files:
{stat}

Diff (may be truncated):
{diff}
"""


def git(*args: str) -> str:
    return subprocess.run(["git", *args], capture_output=True, text=True, encoding="utf-8", check=True).stdout


def draft() -> str | None:
    stat = git("diff", "--cached", "--stat")
    if not stat.strip():
        return None

    diff = git("diff", "--cached", "--unified=2", "--", ".", ":(exclude)*.lock", ":(exclude)RULES.md")[:MAX_DIFF_CHARS]
    body = json.dumps({
        "model": os.environ.get("WILDJACKS_AI_MODEL", "qwen3.5:9b"),
        "prompt": PROMPT.format(stat=stat, diff=diff),
        "stream": False,
        "think": False,
        "options": {"temperature": 0.2, "num_predict": 300},
    }).encode()
    host = os.environ.get("OLLAMA_HOST", "http://localhost:11434").rstrip("/")
    request = urllib.request.Request(f"{host}/api/generate", body, {"Content-Type": "application/json"})
    with urllib.request.urlopen(request, timeout=float(os.environ.get("WILDJACKS_AI_TIMEOUT", "90"))) as response:
        text = json.load(response).get("response", "").strip()

    return text.strip("`").strip() or None


def main() -> int:
    message_file = sys.argv[1]
    source = sys.argv[2] if len(sys.argv) > 2 else ""
    if source or os.environ.get("WILDJACKS_AI_COMMIT", "1") == "0":
        return 0  # -m, -F, merge, squash, amend: leave the message alone

    try:
        message = draft()
    except Exception as error:  # never block a commit
        print(f"(local commit draft skipped: {error})", file=sys.stderr)
        return 0

    if message:
        with open(message_file, encoding="utf-8") as f:
            existing = f.read()
        with open(message_file, "w", encoding="utf-8") as f:
            f.write(f"{message}\n\n# Drafted by the local model. Edit before saving; check it says nothing about game rules.\n{existing}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
