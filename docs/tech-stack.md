# Tech stack

_Last updated: 2026-12-09. Update when a tool, version or platform decision changes, and add a decision record for the reason._

| Area          | Choice                                         | Notes |
| ------------- | ---------------------------------------------- | ----- |
| Language      | C# (nullable enabled, file-scoped namespaces)  | Author requirement. |
| Engine        | Godot **4.7.2 .NET (mono)**                    | MIT-licensed, no fees ([ADR 0001](decisions/0001-godot-dotnet-csharp.md)). |
| Rules engine  | `WildJacks.Core`, class library, `net8.0`      | No Godot dependency ([ADR 0002](decisions/0002-pure-csharp-rules-engine.md)). |
| Godot project | `game/WildJacks.Game.csproj`, `Godot.NET.Sdk/4.7.2`, `net8.0` | References Core. No implicit usings: add `using System.Linq;` etc. |
| Tests         | xUnit (`WildJacks.Core.Tests`, `net8.0`)       | Internals visible to tests. |
| .NET          | SDKs 9.0 / 10.0 installed; .NET 8 runtime      | Newer SDKs build `net8.0` fine. |
| Source control| Git, private GitHub repo `Epenthetic/wild-jacks`, branch `main` | Line endings normalized to LF via `.gitattributes`. |

## Local setup (author's machine)

- Godot editor: `G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe` (not on PATH). Use the `_console.exe` beside it for headless runs.

## Commands

```powershell
dotnet build WildJacks.sln
dotnet test  WildJacks.sln

# Run the Godot project headless (prints to stdout)
& "G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --headless --path game --quit-after 10
```

## Platforms

- Target: cross-platform. Desktop and mobile exports are supported by Godot 4 C#.
- Web: Godot 4 C# projects have not supported web export; re-check the current Godot release before planning a browser build.
- Which platforms ship first is undecided.

## Planned (not set up yet)

- **CI/CD:** builds, tests and Godot exports in a CI system (for example GitHub Actions), with dev, test, stage and publish environments.
- **Infrastructure:** the author asked for Terraform. Terraform provisions infrastructure (servers, storage, repo settings such as branch protection); the split between Terraform and CI needs confirming with the author before building it.
- **Branch protection:** once the prototype exists, all changes reach `main` through reviewed pull requests.
