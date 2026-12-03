# Contract: `sv run`

Command contract for [data-model.md](../data-model.md). Diagnostics are [diagnostics.md](diagnostics.md). There is no HTTP surface.

## Executable

| Item | Value |
| --- | --- |
| Project | `src/SoloDevVault.Cli` |
| Assembly name | `sv` |
| Arguments | The words after the executable. `dotnet run --project src/SoloDevVault.Cli -- run …` passes `run` and the following words. |

`Main` constructs `RepositoryManifestReader`, `RequiredSecretReader`, and `ChildProcessHost` with their public constructors, calls `RunCommand.ExecuteAsync`, and returns that integer. It does not catch exceptions. It does not register a cancel-key handler. It passes no cancellation token.

## Composer

Namespace: `SoloDevVault.Run`. Assembly: `SoloDevVault`.

```text
ExecuteAsync(arguments, error, cancellationToken) -> Task<int>
```

| Parameter | Rule |
| --- | --- |
| `arguments` | Words after the executable. Null is treated as no words. |
| `error` | The error stream. Failures write one line here. Success writes nothing. |
| `cancellationToken` | Optional. The console passes none. A cancelled token throws `OperationCanceledException` from the manifest read or the secret read. The composer does not catch it and does not start the child. |

The return value is the process exit code of a completed command. It is not returned for an interrupt.

### Order of work

1. If the first word is not exactly `run`, write the unknown-command sentence and return 1.
2. If the program word is missing, empty, or whitespace only, write the missing-program sentence and return 1.
3. If the program word begins with `-`, write the options sentence and return 1.
4. Read `solo-vault.json` in `Directory.GetCurrentDirectory()`. On absence or rejection, write that sentence and return 1. Do not prepare a sign-in.
5. Read current secret values for the accepted mappings, in file order. On failure, write the reader's message and return 1. Do not start a program. Do not keep the values.
6. Start the program through `ChildProcessHost` in the current directory, with the existing environment, the mapped assignments, and the argument list. Write nothing before the start.
7. If the host returns `Exited`, return that status and write nothing after the start.
8. If the host returns `Failed`, write the host message and return 1. Do not present that 1 as a program exit status.

There is no timeout. Elapsing 30 seconds is not a failure.

### What the command does not do

- Search parent directories, accept a profile, or read a file other than `solo-vault.json` in the current directory.
- List, write, or version secrets, or read a secret the manifest does not name.
- Use a hosted application identity, a client secret, or a credential other than the Azure CLI sign-in already inside `RequiredSecretReader`.
- Run the program through a shell, interpret `|` or `>`, relay standard streams, or set the parent environment or working directory.
- Export values, write user-secrets, or keep values after the child exits.
- Add `sv doctor`, `sv get`, `sv list`, `sv set`, `sv sync`, `sv env`, or `sv init`.

## Exit codes

| Completed outcome | Process exit code | Error stream |
| --- | --- | --- |
| Unknown command, missing program, options, missing manifest, rejected manifest, failed secret read, or child start failure | 1 | One diagnostic line |
| Child started and the machine reports status N, including 0 and 1 | N | Empty of Solo Dev Vault text |

An interrupt while the vault is still being contacted is not a row in this table. The process ends with the status the machine reports for that interrupt, and the program does not start.

## Streams

When the developer's input, output, and error are a terminal, the child uses that terminal. When they are pipes, the child uses those pipes. The host leaves redirects unset. Solo Dev Vault text is written only with the error writer, and only when the program does not start.
