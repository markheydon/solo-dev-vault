# Quickstart: `sv run`

Validation for [contracts/command.md](contracts/command.md). The default commands do not sign in to Azure.

## Prerequisites

- .NET 10 SDK, as pinned in `global.json`.
- Repository root as the working directory.
- Linux CI or the Dev Container provides `/bin/sh`. WSL, a Dev Container, and a Codespace count as Linux.
- No `az login` and no Key Vault for the default checks.

Invoke the command as:

```bash
dotnet run --project src/SoloDevVault.Cli --no-build -- run <program> [arguments...]
```

Build first with the Release configuration used below. Installing `sv` on a fresh machine is slice R5 and is not part of this quickstart.

## Default checks

Run the suite:

```bash
dotnet test SoloDevVault.slnx -c Release
```

The `sv run` tests must pass with no network. They cover:

1. No words, and a first word other than `run`, print `The command is sv run.` and return 1. The gateway is not called.
2. `run` with no program, and `run` with a whitespace program, print `The program is missing.` and return 1. The manifest is not opened.
3. `run` whose program begins with `-` prints `This command does not accept options.` and returns 1. The manifest is not opened.
4. A current directory with no `solo-vault.json` prints `There is no manifest in the current directory.` and returns 1. A parent directory that has a file does not change that result. The gateway is not called.
5. A rejected manifest prints that diagnostic message only, returns 1, and does not call the gateway. A sentinel in the rejected file is absent from the message.
6. A substitute gateway that fails the first mapped secret returns 1 with that reader's message only. No child starts. No secret value appears in the message or the parent environment.
7. The same substitute pattern covers each required secret-read diagnostic kind offline (not signed in, not allowed, no current value, vault could not be reached, and secret could not be read for ambiguous cases). Each returns 1, writes the reader's fixed sentence, and starts no child.
8. When the substitute returns the first mapped value and fails the second name in manifest order, no child starts, exit code is 1, and text from the successful read is absent from the parent environment and from stderr.
9. A substitute gateway that returns two values, including an empty value and one value shared by two environment names, starts `/bin/sh`. The child exits 0 only when it sees those values, and exits 3 when the script asks for 3. Solo Dev Vault writes nothing. The parent environment and working directory are unchanged.
10. A program name that cannot be started, after a successful substitute read, prints the host start sentence, returns 1, and does not include a sentinel value.
11. The composer sources do not call `SetEnvironmentVariable`, `Kill`, `CancelKeyPress`, or `DefaultAzureCredential`, and do not catch `Exception` to print `Exception.Message`. `Program.cs` uses only the public `RequiredSecretReader` constructor.
12. `docs/reference/sv-run.md` states the short-lived exposure required by the spec: values live only in the program environment, inspection can read them, this is not secure or invisible storage, the shell is unchanged, and Solo Dev Vault does not keep the values afterwards.

Tests that change the current directory or the process environment sit in one collection that does not run in parallel.

The default suite does not wait 30 seconds, does not send a stop signal, and does not call Azure. A prompt live run under 30 seconds is the optional check below.

## Optional live check

This check is not part of `dotnet test`. It needs `az login` and a vault the signed-in developer can already read. Do not paste a secret value into a commit, a log, or a test name.

1. In a temporary directory, write the canonical `solo-vault.json` from the spec, using a vault and secret names that already exist for that developer.
2. Run `sv run` with a program that exits 0 only when the two mapped variables hold the current values, and that prints nothing.
3. Confirm the process exit code is 0, Solo Dev Vault wrote nothing, the typed command contains neither value, and the shell environment is unchanged.
4. Repeat with a program that exits 3 and confirm the shell receives 3.
5. Repeat with no sign-in, with a secret name that has no current value, and with a vault name that cannot be reached. Confirm exit code 1, no child, and an error line that names the vault and, where the read contract allows it, the secret. Confirm the line does not contain a value.
6. Read `docs/reference/sv-run.md` and confirm the exposure statement without a second explanation.

On Windows, a program name that resolves only to a `.cmd` or `.bat` file follows the child-host rule: the start sentence, exit code 1, and no secret value in the message.
