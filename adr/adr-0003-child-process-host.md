---
title: "ADR-0003: Child process host (R3)"
status: "Accepted"
date: "2026-12-02"
authors: "Solo Dev Vault maintainers"
tags: ["architecture", "process", "r3"]
---

# ADR-0003: Child process host (R3)

**Status:** Accepted

## Context

Slice R3 must start one program with caller arguments and environment assignments, wait until that program exits, and return its exit status. The parent shell must keep its environment and working directory. Supplied values must not appear in messages, arguments, or the parent environment. A failure to start is a distinct outcome without an exit code. On Windows, a name that resolves only to `.cmd` or `.bat` must not start.

## Decision

- Implement the host in the existing `SoloDevVault` project under public namespace `SoloDevVault.ChildProcess`.
- Expose `ChildProcessHost.RunAsync` returning `ChildRunOutcome` (`Exited` with an exit code or `Failed` with `ChildRunFailure`). Do not throw for rejected input or start failures.
- Reuse internal `ManifestNameValidator.IsValidEnvironmentName` for environment name checks before any `Process.Start` call.
- Start with `ProcessStartInfo.UseShellExecute` false, `ArgumentList` only, inherited standard streams, and an unset working directory. Do not call `Environment.SetEnvironmentVariable`, `Kill`, or `cmd.exe`.
- Apply assignments only on `ProcessStartInfo.Environment` after copying the parent block when at least one assignment is present.
- Map every `Process.Start` or wait exception to `StartFailed` with a fixed start sentence; never copy `Exception.Message`.
- Record fixed diagnostics in `ChildRunMessages`; build the start and duplicate sentences by concatenation.

## Consequences

### Positive

- **POS-001**: Real child processes on Linux CI prove environment hand-off and exit codes without mocks.
- **POS-002**: Result types keep platform text and supplied values out of caller-visible failures.
- **POS-003**: One assembly matches R1 and R2 proportionality.

### Negative

- **NEG-001**: Windows `.cmd` shims fail as start failures until a later slice adds an explicit shell policy.
- **NEG-002**: FR-007 stop-signal scenarios require manual quickstart checks; the default suite does not simulate Ctrl+C.

## Alternatives Considered

### Shell wrapper (`cmd.exe /c` or `sh -c`)

- **ALT-001**: **Description**: Run the program through a shell so batch files and path search work like an interactive terminal.
- **ALT-002**: **Rejection Reason**: Shell interpretation is a leak path for values and violates the clarified spec for `.cmd` files.

### `UseShellExecute` true

- **ALT-003**: **Description**: Use the default shell execute path for document and batch resolution.
- **ALT-004**: **Rejection Reason**: Windows would run `.cmd` files and the host would not control argument passing.

### Separate launcher project or interface

- **ALT-005**: **Description**: Isolate process start behind another assembly or a substituted interface in every test.
- **ALT-006**: **Rejection Reason**: Behaviour under test is real parent/child environment and exit status; a substitute would not prove the contract.

## Implementation Notes

- **IMP-001**: Production types live under `src/SoloDevVault/ChildProcess/`; tests under `tests/SoloDevVault.Tests/ChildProcess/`.
- **IMP-002**: `EnvironmentAssignment.ToString()` and debugger display return the fixed label `EnvironmentAssignment` only.
- **IMP-003**: Merge gates are Release build with warnings as errors and full `dotnet test`.

## References

- **REF-001**: [specs/003-child-process-host/spec.md](../specs/003-child-process-host/spec.md)
- **REF-002**: [specs/003-child-process-host/contracts/](../specs/003-child-process-host/contracts/)