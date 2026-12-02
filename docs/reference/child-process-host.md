---
title: Child process host
parent: Reference
nav_order: 3
---

# Child process host

Slice **R3** starts one program with caller arguments and environment assignments, waits until that program exits, and returns its exit status. Assignments apply only on the child environment block; the parent shell keeps its environment and working directory. The host does not read `solo-vault.json`, call Azure, or write secrets to disk, logs, or telemetry.

**Status:** Normative for slice R3. The public API matches [specs/003-child-process-host/spec.md](https://github.com/markheydon/solo-vault/blob/main/specs/003-child-process-host/spec.md). The `sv run` command (slice R4) calls this host through `RunCommand`; see [sv run](sv-run.md) for exposure and composition.

## Platforms

| Rule | Value |
| --- | --- |
| Primary targets | Windows and Linux (WSL, Dev Containers, and GitHub Codespaces run the Linux path) |
| Program name | One executable; not a shell command line |
| Windows batch | Names that resolve only to `.cmd` or `.bat` fail as `StartFailed` without starting `cmd.exe` |
| Shell | `UseShellExecute` false; arguments pass through `ProcessStartInfo.ArgumentList` only |

## Naming and validation

Environment names use the same rules as manifest environment variable names (see [Repository manifest](repository-manifest.md#naming-rules)). The host reuses `ManifestNameValidator.IsValidEnvironmentName` before any start attempt.

Validation order:

1. Reject a missing program (null, empty, or whitespace only).
2. Reject the first illegal or null environment name.
3. Reject the first duplicate pair of accepted names under ordinal ignore-case comparison.
4. Reject values containing `U+0000` or null argument entries before `Process.Start`.
5. Start the program, wait until exit, return the exit code.

Whitespace is not trimmed on names or values except where the platform stores a null assignment value as empty text in the child block.

## Public API

Namespace: `SoloVault.ChildProcess`. Types include:

| Type | Role |
| --- | --- |
| `ChildProcessHost` | `RunAsync(program, arguments, environment)` |
| `ChildRunOutcome` | `Exited` with `ExitCode`, or `Failed` |
| `EnvironmentAssignment` | `Name` and `Value`; `ToString()` is a fixed label and never includes the value |
| `ChildRunFailure` | `Kind`, `Message`, and optional `ProgramName` or duplicate name fields |
| `ChildRunFailureKind` | `Program`, `EnvironmentName`, `Duplicate`, `StartFailed` |

### Run behaviour

- **Arguments and environment** are ordered lists; null lists are treated as empty.
- **No cancellation token.** The host does not register console handlers, does not kill the child, and does not return while the child is still running.
- **Standard I/O** is inherited from the parent (redirects stay false).
- **Working directory** is unset so the child inherits the parent's current directory.
- When there are zero assignments, `ProcessStartInfo.Environment` is not modified so the runtime inherits the parent block. When there is at least one assignment, the host copies the parent block and applies each name and value on the child block only.
- Rejections and start failures return `ChildRunOutcome.Failed`. They do not throw. Runtime exceptions from start or wait map to `StartFailed` with a fixed start sentence; `Exception.Message` is never copied.

### Failure messages

Failed runs use fixed UK English sentences from the diagnostics contract. Examples:

| Kind | Message (pattern) |
| --- | --- |
| `Program` | `The program is missing.` |
| `EnvironmentName` | `The environment name check failed.` |
| `Duplicate` | `The environment names '{first}' and '{second}' are duplicates.` |
| `StartFailed` | `The program '{program}' could not be started.` |

Rejected name or program text never appears in `Program` or `EnvironmentName` messages. Supplied values never appear in any message or in `EnvironmentAssignment.ToString()`.

## Library behaviour

The parameterless `ChildProcessHost` constructor uses `System.Diagnostics.Process` directly. There is no shell wrapper and no stream capture.

Contributors can validate R3 with:

```bash
dotnet test SoloVault.slnx -c Release
```

Tests start real child processes (for example `/bin/sh` on Linux). Manual stop-signal checks from [specs/003-child-process-host/quickstart.md](https://github.com/markheydon/solo-vault/blob/main/specs/003-child-process-host/quickstart.md) are not part of the default CI suite.

## Related reading

- [Repository manifest](repository-manifest.md) - environment variable naming rules reused for assignments
- [Required secret reader](required-secrets.md) - in-memory values `sv run` passes into R3
- [sv run](sv-run.md) - slice R4 command that composes this host
- [Product model](../explanation/product.md) - child-only secret exposure in Epic E1
- [ADR-0003: Child process host](https://github.com/markheydon/solo-vault/blob/main/adr/adr-0003-child-process-host.md) - no-shell decision and outcome model
- [sv-run-mvp roadmap](https://github.com/markheydon/solo-vault/blob/main/specs/sv-run-mvp/roadmap.md) - slice R3 status in Epic E1