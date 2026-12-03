# Contract: Run composer

In-process composer for [command.md](command.md). The console project is the executable. This type is what the tests call.

Namespace: `SoloDevVault.Run`. Assembly: `SoloDevVault`.

## Type

`RunCommand` is a sealed class.

```text
RunCommand(RepositoryManifestReader manifests, RequiredSecretReader secrets, ChildProcessHost children)
ExecuteAsync(IReadOnlyList<string>? arguments, TextWriter error, CancellationToken cancellationToken = default) -> Task<int>
```

The constructor stores those three collaborators. It does not read a file, contact Azure, or start a process.

`ExecuteAsync` follows the order in [command.md](command.md). It returns the process exit code of a completed command.

## Collaborators

| Collaborator | Production construction | Test construction |
| --- | --- | --- |
| `RepositoryManifestReader` | Public parameterless constructor | The same public type, aimed at a temporary current directory |
| `RequiredSecretReader` | Public parameterless constructor, which uses the Azure CLI credential | Internal constructor with the existing gateway substitute |
| `ChildProcessHost` | Public parameterless constructor | The same public type, starting a real program such as `/bin/sh` |

The console project uses the public constructors only. It does not need `InternalsVisibleTo`.

## Values

On a successful read, each `EnvironmentAssignment` uses the mapping's environment variable name and the value at the same index in the reader's success list. The assignment's string form stays the fixed label from the child-process contract. `RunCommand` does not add a type that stores secret text after `ExecuteAsync` returns.

## Errors the composer does not throw for a completed command

Unknown commands, missing programs, options, absent and rejected manifests, failed reads, and failed starts return 1. They do not throw.

`OperationCanceledException` propagates when `cancellationToken` is cancelled during the file read or the secret read. Its message must not include a secret value. The console does not cancel, so this path is for a caller that supplies a token.

Other exceptions from the existing readers stay as those readers already define them. The composer does not catch `Exception` and does not copy `Exception.Message` into the error writer.
