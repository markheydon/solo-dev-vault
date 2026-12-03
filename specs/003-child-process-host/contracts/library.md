# Contract: Child process host

In-process API for [data-model.md](../data-model.md). There is no CLI and no HTTP surface in this slice.

Namespace: `SoloDevVault.ChildProcess`. Assembly: `SoloDevVault`.

## Types

Request fields are the arguments of `RunAsync`, plus `EnvironmentAssignment` for one name and value. They are not a document type.

Result:

- `ChildRunOutcome` with kind `Exited` or `Failed`.
- `Exited` carries `ExitCode`. `Failed` carries a `ChildRunFailure` and no exit code.
- `EnvironmentAssignment` has `Name` and `Value`. Its string form and debugger display are the fixed label `EnvironmentAssignment` and do not include `Value`.
- `ChildRunFailure` has `Kind`, `Message`, and the optional fields in [diagnostics.md](diagnostics.md). Its string form is the fixed label `ChildRunFailure`.
- `ChildRunOutcome` string form is the fixed label `ChildRunOutcome`.

`Kind` on the failure is a closed enumeration. Names match the diagnostics contract.

## Operation

```text
RunAsync(program, arguments, environment) -> Task<ChildRunOutcome>
```

`arguments` and `environment` are ordered lists. Null lists are empty. The host does not accept a manifest path, a vault name, a secret name, or a cancellation token.

### Order of work

1. If the program is null, empty, or whitespace only, return `Failed` with kind `Program`. Do not start a process.
2. If any environment name is null or fails the manifest environment-name rule, return `Failed` with kind `EnvironmentName`. Do not start a process. Do not also report a duplicate or a missing program.
3. If two accepted names are equal under ordinal ignore-case, return `Failed` with kind `Duplicate` and those two spellings. Do not start a process.
4. If any value contains `U+0000`, or any argument is null, return `Failed` with kind `StartFailed`. Do not call `Process.Start`.
5. Start the program with `UseShellExecute` false, `ArgumentList` equal to the caller's arguments, redirects false, and the working directory left unset. Apply assignments only on the child environment block.
6. Wait until the process exits. Return `Exited` with `Process.ExitCode`.
7. If start or the wait throws, return `Failed` with kind `StartFailed` and no exit code.

### Cancellation and stop

`RunAsync` has no cancellation token. It does not kill the child, does not create a new process group, and does not register a console cancel handler. A stop delivered by the terminal is handled by the child. If the child keeps running, the task keeps waiting.

### What the operation does not do

- Open `solo-vault.json` or any other file, and does not write a log or a captured stream.
- Contact Azure, sign the developer in, or fetch a secret.
- Run the program through a shell, or start a name that exists only as a Windows `.cmd` or `.bat` file.
- Change the parent environment or the parent working directory.
- Put a supplied value on the program name, the argument list, or the outcome.
- Return while the child is still running.

## Composition

`ChildProcessHost` has a public constructor with no arguments. That constructor uses `System.Diagnostics.Process` as described in [research.md](../research.md).

An internal start-info builder is visible to `SoloDevVault.Tests` through the existing `InternalsVisibleTo`. It is not a public type. Production callers use `RunAsync` only.

## Errors the API does not use for a rejected request or a failed start

Rejections and start failures are outcomes, not thrown exceptions. The implementation must not throw `Win32Exception`, `IOException`, `InvalidOperationException`, or `ArgumentException` to the caller for those cases. Those may occur inside start or wait and must be replaced with a `ChildRunFailure` whose message is the fixed start sentence.
