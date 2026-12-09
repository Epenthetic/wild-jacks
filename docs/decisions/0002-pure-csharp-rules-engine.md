# 0002. Keep the rules engine as a pure C# library

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

Game rules are intricate and change as the author clarifies them. They need fast, exhaustive tests, and a future online server must run the same rules.

## Decision

All rules live in `src/WildJacks.Core`, a plain .NET class library with no Godot references. The Godot project (`game/`) references it and is presentation only. Tests use xUnit in `tests/WildJacks.Core.Tests`.

## Consequences

- Rules are tested with plain `dotnet test`, no engine needed.
- Godot code must never decide legality or scoring.
- An authoritative server can host Core unchanged.
