# Implementation Plan: `sv run`

**Branch**: `004-sv-run` | **Date**: 2026-12-02 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/004-sv-run/spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

Slice R4 is the `sv run` command. A developer in a directory that contains an accepted `solo-vault.json` runs `sv run` plus a program and arguments. The program receives the current secret values under the environment names in that file. The parent shell stays unchanged. When the program starts, the process exit code is the program's status and Solo Dev Vault writes nothing. When it does not start, the process exit code is 1 and the error line does not contain a secret value.

Compose the existing slices. Check the verb, the program name, and a leading `-` before opening a file. Read `solo-vault.json` only in the current directory with `RepositoryManifestReader`. Read the mapped current values with `RequiredSecretReader`. Start the program with `ChildProcessHost`. Add a thin `sv` console project and a `RunCommand` composer in the class library. Do not add a package, a timeout, or a cancel-key handler. State the short-lived child-environment exposure in `docs/reference/sv-run.md`.

## Technical Context

**Language/Version**: C# on .NET 10 (`net10.0`, SDK band in `global.json`)

**Primary Dependencies**: The existing `SoloDevVault` library, including `Azure.Identity` and `Azure.Security.KeyVault.Secrets` already pinned for slice R2. The console project references that library only. No new NuGet package.

**Storage**: The manifest remains the git file `solo-vault.json` in the current directory. Secret values are not written to a file, a log, or the parent environment. They exist in the child environment until that process exits.

**Testing**: xUnit v3 with Microsoft.Testing.Platform and built-in `Assert`. Composer tests use the internal secret gateway substitute and, on Linux, `/bin/sh`. No live Azure in the default suite. NSubstitute only at the existing gateway boundary.

**Target Platform**: Windows and Linux. WSL, a Dev Container, and a Codespace are Linux. The executable name is `sv`. Fresh-machine install is slice R5; this slice is runnable with `dotnet run --project src/SoloDevVault.Cli`.

**Project Type**: Class library plus a console host. The library keeps the manifest reader, the secret reader, the child host, and the new composer. The console project is `Main` only.

**Performance Goals**: When the vault answers promptly and the program exits immediately, the command completes in under 30 seconds (SC-001). That figure is a target, not a deadline. The command waits until the platform succeeds or fails. The default suite does not encode a latency benchmark and does not wait 30 seconds.

**Constraints**: No secret value in the shell, arguments, files, logs, telemetry, exception text, or Solo Dev Vault diagnostics. No shell execution. No stream relay. No parent environment or working-directory change. An interrupt during the vault wait is not rewritten as exit code 1. UK English. No em dash. Warnings are errors. Public members need XML documentation. The default suite passes without Azure credentials or network access to Key Vault.

**Scale/Scope**: One current directory, one manifest, the mappings in that file, and one child process. Typical manifests have two or three mappings. Other `sv` commands, profiles, parent-directory search, and install are out of this slice.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

### Pre-research

| Gate | Result | Evidence |
| --- | --- | --- |
| I. Secrets safety | Pass | Values are injected only through the child host. Failures use the existing diagnostic sentences. The parent shell is unchanged. Exit status is preserved when the child starts, and is 1 when it does not. |
| II. Azure Key Vault and Entra | Pass | The composer calls `RequiredSecretReader`, which already uses `AzureCliCredential` only. No client secret and no hosted identity are added. |
| III. Tests without live Azure | Pass | Invocation and manifest failures need no network. Secret failures use the existing gateway substitute. Child exit codes use `/bin/sh`. |
| IV. Scope and architecture | Pass | Work stays on roadmap R4 and uses R1, R2, and R3 unchanged. The new console project is the host boundary ADR-0001 deferred until this slice. An ADR records it with the implementing change. No new package. |
| V. Engineering quality gates | Pass | `net10.0`, warnings as errors, XML docs, UK English, and the existing format, build, and test gates. |

### Post-design

Re-checked after `research.md`, `data-model.md`, `contracts/`, and `quickstart.md`. The design still composes the three existing public types, adds one composer and one console project, and leaves secret text off the command result. The console does not catch exceptions or cancel the vault wait. Tests stay offline. The product page carries the exposure statement. No gate failed. No entry in Complexity Tracking.

No package is added. Azure packages remain the ones R2 already pinned.

## Project Structure

### Documentation (this feature)

```text
specs/004-sv-run/
├── plan.md              # This file
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/           # Phase 1
│   ├── command.md
│   ├── library.md
│   └── diagnostics.md
├── checklists/
│   └── requirements.md
└── tasks.md             # Phase 2 (/speckit-tasks)
```

### Source Code (repository root)

```text
src/SoloDevVault/
├── Manifest/                 # existing R1 reader
├── Secrets/                  # existing R2 reader
├── ChildProcess/             # existing R3 host
└── Run/
    └── RunCommand.cs

src/SoloDevVault.Cli/
├── SoloDevVault.Cli.csproj      # AssemblyName sv, OutputType Exe
└── Program.cs

tests/SoloDevVault.Tests/
└── Run/
    ├── RunCommandTests.cs
    └── RunCommandSourceConstraintsTests.cs

docs/reference/sv-run.md      # product description required by FR-013
adr/adr-0004-sv-run.md
```

**Structure Decision**: Keep `src/SoloDevVault` as the class library and add `src/SoloDevVault.Cli` so the executable name is `sv`. Put `RunCommand` in the library so tests can reuse the internal secret gateway. `Program.cs` only constructs the public readers and host, calls the composer with `Console.Error`, and returns the exit code. Add the console project to `SoloDevVault.slnx`. With the implementing change, add `adr/adr-0004-sv-run.md` (Accepted) for that host boundary, and add `docs/reference/sv-run.md` for the exposure statement. Update the ADR index and the existing product and child-host pages so they describe this command without claiming the values are secure or invisible storage. Do not add a test project or a NuGet package.

## Complexity Tracking

No constitution violations require justification.

## Implementation notes for `/speckit-tasks`

- Public command behaviour is fixed by [contracts/command.md](contracts/command.md), [contracts/library.md](contracts/library.md), and [contracts/diagnostics.md](contracts/diagnostics.md). Do not add a second error vocabulary.
- Invocation checks and manifest absence or rejection happen before `RequiredSecretReader` is called. A failed read happens before `ChildProcessHost` is called.
- Pass secret names in mapping order. Zip environment variable names to the success list by index. A repeated secret name uses the reader's existing single fetch.
- Leave the child working directory and standard-stream redirects unset. Do not call `Environment.SetEnvironmentVariable`.
- Do not register `Console.CancelKeyPress` and do not create a 30 second timeout. Do not catch `OperationCanceledException` in `Main` or in `RunCommand`.
- On `Exited`, write nothing and return the child status. On any completed non-start, write one line and return 1.
- `docs/reference/sv-run.md` must contain the FR-013 statement in those terms: program environment only, inspection can read the values, deliberate short-lived exposure rather than secure or invisible storage, shell unchanged, values not kept after exit.
- Tests live in `tests/SoloDevVault.Tests`, follow `Method_State_Expected`, and use built-in `Assert`. Directory and environment tests share one non-parallel collection. Assert the exit code, the exact sentence, and that a sentinel value is absent.
- Do not add a NuGet package.
- Out of scope: install, profiles, parent-directory discovery, `sv env`, user-secrets, and any other `sv` command.
