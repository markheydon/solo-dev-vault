# Quickstart: Child Process Host

Validation for the host in [contracts/library.md](contracts/library.md). The default commands do not sign in to Azure and do not start a shell wrapper.

## Prerequisites

- .NET 10 SDK, as pinned in `global.json`.
- Repository root as the working directory.
- Linux CI or the Dev Container provides `/bin/sh`. WSL counts as Linux.
- No `az login` and no Key Vault.

## Default checks

Run the suite:

```bash
dotnet test SoloDevVault.slnx -c Release
```

The child-host tests must pass with no network. They cover:

1. A blank program returns `The program is missing.` A sentinel placed in that program text is absent from the message. An illegal environment name on the same request does not change the sentence.
2. A legal program and an illegal environment name return `The environment name check failed.` The message does not contain a sentinel placed in the rejected name or in a value. No process starts.
3. `PATH` and `Path`, in that order, return a duplicate sentence that contains both spellings and neither value.
4. A value that contains a null character returns the start sentence. The message contains the program name and does not contain the value. No process starts.
5. On Linux, `/bin/sh` with an exit script returns status 0 and status 3 as `Exited`. A program name that does not exist returns `StartFailed` and no exit code. The message does not contain a sentinel value.
6. A child started with one assignment exits successfully only when it can read that value. After the call, the parent process does not have that name. An assignment that replaces a parent value leaves the parent value in place.
7. An argument that contains a space or `|` is one argument. The child sees the existing parent environment and the parent working directory. The parent directory is unchanged when the call returns.
8. The internal start info uses `UseShellExecute` false, leaves all three redirects false, leaves the working directory unset, and copies arguments in order.
9. The child-process sources do not reference `Kill`, `cmd.exe`, `SetEnvironmentVariable`, `RedirectStandardOutput`, `RedirectStandardError`, `RedirectStandardInput`, or `solo-vault.json`.
10. `ToString` on an assignment does not contain the value.

Tests that read or write the process environment, or the current directory, sit in one collection that does not run in parallel.

Windows-only checks are skipped on Linux. When the OS is Windows they start a temporary `.cmd` file and expect `StartFailed`, with the sentinel value absent from the message.

The default suite does not send Ctrl+C and does not measure the five-second bound. Immediate children are the stand-in for SC-001. The host waits with the timeout-free `WaitForExitAsync()`.

## Optional manual check

This check is not part of `dotnet test`.

1. From a shell that does not define `FREEAGENT_CLIENT_ID`, run a small program through `ChildProcessHost` that prints that variable and exits with a chosen status.
2. Confirm the status is the one the program exited with, the text appeared on the same terminal, and the shell still does not define `FREEAGENT_CLIENT_ID`.
3. Start a program that ignores the normal stop, press that stop once, and confirm the host is still waiting. When the program later exits, confirm the host reports that later status.
4. On Windows, ask for a name that exists only as a `.cmd` or `.bat` file and confirm the start sentence, with no exit status.

Do not paste a real secret value into a commit, a log, or a test name.
