# Implementation Plan: Child Process Host

**Branch**: `003-child-process-host` | **Date**: 2026-12-02 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/003-child-process-host/spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

Slice R3 starts one program with the caller's arguments and environment assignments, waits until that program exits, and returns the exit status. The parent shell keeps its environment and working directory. Supplied values stay out of arguments, files, and messages. A failure to start is not an exit status. On Windows a name that resolves only to `.cmd` or `.bat` does not start.

Implement that contract in the existing `SoloDevVault` class library. Check the program name and environment names before any process starts, reusing the manifest environment-name rule. Start through `Process` with `UseShellExecute` false, an argument list, and inherited standard streams. Map every start or wait exception to the fixed start sentence, and never copy runtime exception text. Tests start `/bin/sh` on Linux and do not need Azure.

## Technical Context

**Language/Version**: C# on .NET 10 (`net10.0`, SDK band in `global.json`)

**Primary Dependencies**: Shared framework only. `System.Diagnostics.Process` starts the child. No new NuGet package.

**Storage**: N/A. Assignments live in the child environment until that process exits. The host does not write them to a file or keep them on the outcome.

**Testing**: xUnit v3 with Microsoft.Testing.Platform and built-in `Assert`. Real child processes for exit status and environment delivery. No mocks and no Azure. Windows `.cmd` cases are skipped unless the OS is Windows. CI is Ubuntu. FR-007 wait-without-kill and no host timeout are asserted in the suite; developer stop signals (Ctrl+C and stop-ignored children) are verified manually via `quickstart.md` and task T041 before merge, not in CI.

**Target Platform**: `net10.0` class library used later by the `sv` CLI on Windows and Linux. WSL, a Dev Container, and a Codespace are Linux. This slice does not add a CLI.

**Project Type**: Library inside the current single production project.

**Performance Goals**: A program that exits immediately finishes in under 5 seconds when the machine is otherwise idle (SC-001). The host does not add its own time limit. The default suite does not encode a latency benchmark.

**Constraints**: No supplied value in the parent shell, arguments, files, logs, telemetry, exception text, or diagnostics. Name failures happen before start and do not echo the rejected text. No shell, no stream relay, no forced kill. UK English. No em dash. Warnings are errors. Public members need XML documentation.

**Scale/Scope**: One program, one argument list, and the assignments in a single request. Typical requests are the two or three variables in a manifest. `sv run`, manifest discovery, Azure reads, `sv env`, and user-secrets are out of this slice.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

### Pre-research

| Gate | Result | Evidence |
| --- | --- | --- |
| I. Secrets safety | Pass | FR-009 and FR-010 keep values out of the parent shell, arguments, files, and messages. The child environment is the only destination. Exit status is preserved. This slice does not display values. |
| II. Azure Key Vault and Entra | Pass | This slice does not contact Azure and does not introduce a client secret. Identity remains the later read slice's concern. |
| III. Tests without live Azure | Pass | Name checks are pure. Process tests use `/bin/sh` and need no network or vault. |
| IV. Scope and architecture | Pass | Work stays on roadmap R3. One existing project. The new public host types are recorded in an ADR with the implementing change. No new package. |
| V. Engineering quality gates | Pass | `net10.0`, warnings as errors, XML docs, UK English, and the existing format, build, and test gates. |

### Post-design

Re-checked after `research.md`, `data-model.md`, `contracts/`, and `quickstart.md`. The design still uses one project, result values instead of exception text, `UseShellExecute` false, inherited streams, and a wait that does not kill the child. `EnvironmentAssignment` does not print its value. Tests stay offline. No gate failed. No entry in Complexity Tracking.

No package is added. `System.Diagnostics.Process` is in the shared framework the project already targets.

## Project Structure

### Documentation (this feature)

```text
specs/003-child-process-host/
├── plan.md              # This file
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/           # Phase 1
│   ├── library.md
│   └── diagnostics.md
├── checklists/
│   └── requirements.md
└── tasks.md             # Phase 2 (/speckit-tasks)
```

### Source Code (repository root)

```text
src/SoloDevVault/
├── Manifest/                 # existing R1 reader; environment-name validator reused
├── Secrets/                  # existing R2 reader; not called from this slice
└── ChildProcess/
    ├── ChildProcessHost.cs
    ├── ChildRunOutcome.cs
    ├── ChildRunFailure.cs
    ├── ChildRunFailureKind.cs
    ├── EnvironmentAssignment.cs
    └── ChildRunMessages.cs   (internal)

tests/SoloDevVault.Tests/
└── ChildProcess/
    ├── ChildProcessHostTests.cs
    └── ChildProcessSourceConstraintsTests.cs

adr/adr-0003-child-process-host.md
```

**Structure Decision**: Keep `src/SoloDevVault` and `tests/SoloDevVault.Tests`. Add a `ChildProcess` folder beside `Manifest` and `Secrets`. Reuse `ManifestNameValidator.IsValidEnvironmentName` rather than copying the name rule. The public surface is the host, the assignment type, and the outcome types. Do not add a CLI project, a probe project, or a second production project. Linux tests start `/bin/sh`, which is a direct executable. With the implementing change, add `adr/adr-0003-child-process-host.md` (Accepted) for this host and the decision not to use a shell, and update the ADR index.

## Complexity Tracking

No constitution violations require justification.

## Implementation notes for `/speckit-tasks`

- Public behaviour is fixed by [contracts/library.md](contracts/library.md) and [contracts/diagnostics.md](contracts/diagnostics.md). Do not add a second error vocabulary.
- Rejections and start failures return `ChildRunOutcome` failed. They do not throw. There is no cancellation token.
- Runtime exceptions from `Process.Start` or `WaitForExitAsync` are caught inside the host. Their `Message` is never copied into a failure, a log, or a rethrown exception.
- Set `UseShellExecute` false. Use `ArgumentList` only. Leave redirects and `WorkingDirectory` unset. Do not set `CreateNewProcessGroup`. Do not call `Kill`.
- Do not search `PATHEXT` and do not start `cmd.exe` for a `.cmd` or `.bat` name. Those names fail as `StartFailed`.
- Apply assignments on `ProcessStartInfo.Environment` only. Do not call `Environment.SetEnvironmentVariable`. A null value is stored as empty text. A value that contains `U+0000` is `StartFailed` before `Process.Start`.
- `EnvironmentAssignment` must not reveal `Value` from `ToString` or a debugger display. Outcome string forms are the type names.
- Tests live in `tests/SoloDevVault.Tests`, follow `Method_State_Expected`, and use built-in `Assert`. Tests that change the process environment or current directory share one non-parallel collection. Assert the exit code, the failure kind, the fixed message, and that a sentinel in a value or a rejected name is absent.
- Do not add a NuGet package.
- Out of scope: parsing `solo-vault.json`, reading Key Vault, the `sv` command, exporting to the parent shell, and user-secrets. The threat note that a child environment is ephemeral exposure belongs to R4.
