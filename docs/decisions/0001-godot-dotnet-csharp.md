# 0001. Use Godot 4 (.NET) with C#

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

The author wants a C# stack and was concerned about engine licensing or fees at scale. The game must be cross-platform.

## Decision

Use Godot 4.x, .NET edition (currently 4.7.2), with C# for all code. Godot is MIT-licensed with no royalties or seat fees.

## Consequences

- Desktop and mobile exports are available; Godot 4 C# projects have not supported web export, so a browser build needs re-checking against the current Godot release.
- The engine editor must be the .NET (mono) build.
