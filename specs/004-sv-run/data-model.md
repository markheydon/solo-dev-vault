# Data Model: `sv run`

Entities for [spec.md](spec.md). The command shape is [contracts/command.md](contracts/command.md). Messages are [contracts/diagnostics.md](contracts/diagnostics.md).

This slice does not invent a second manifest schema, a second secret result, or a second child outcome. It composes [the repository manifest](../001-repository-manifest/data-model.md), [the required secret read](../002-read-required-secrets/data-model.md), and [the child process host](../003-child-process-host/data-model.md).

Secret text exists only inside the secret reader result and the child environment assignments passed to the host. It is not a field on the command result, and it is not written to a file.

## Invocation

The words after the `sv` executable. It is not stored after the command returns.

| Field | Type | Rules |
| --- | --- | --- |
| Verb | string | Must be exactly `run`. Any other first word, including none, is an unknown command. |
| Program | string | The first word after `run`. Missing, empty, or whitespace only is a missing program. A word that begins with `-` is an option, which this command rejects. Any other spelling is kept and is not parsed as a shell command. |
| Arguments | ordered list of strings | The remaining words, in order. Zero arguments is valid. Words are not split again and shell characters are not interpreted. |

Checks run in that order and stop at the first failure. Those failures happen before the manifest is opened.

## Accepted manifest

The `solo-vault.json` in the process current directory, as already defined for slice R1.

| Use | Rule |
| --- | --- |
| Path | `Path.Combine(Directory.GetCurrentDirectory(), "solo-vault.json")` only. Parent directories are not searched. |
| Absent | The command fails. This is not a manifest rejection. |
| Rejected | The command fails with that diagnostic's message. |
| Accepted | `VaultName` and `Mappings` are used as stored, in file order. The command does not add a profile, a second vault, or a version. |

## Mapped value

One current secret text delivered to the child. It is not stored on the command.

| Field | Type | Rules |
| --- | --- | --- |
| Environment name | string | The mapping's environment variable name, spelling unchanged. |
| Value | string | The current secret text for that mapping's secret name, including empty text. |

The secret names are passed to the reader in mapping order. A repeated secret name is read once. Each mapping still receives that current text. The command stops at the first secret failure and discards any text already read. Nothing is written to the parent environment.

## Child result

Present only when `ChildProcessHost` returns `Exited`.

| Field | Type | Rules |
| --- | --- | --- |
| Exit status | int | The status the machine reports, including 0 and 1. This is the process exit code. Solo Dev Vault writes nothing of its own. |

## Command failure

A completed command that did not start the program.

| Field | Type | Rules |
| --- | --- | --- |
| Process exit code | int | Always 1. This is not a program exit status. |
| Message | string | One fixed sentence on the error stream. It names a vault or a secret only when the reused read or manifest rule already allows that name. It never includes a secret value, a token, an argument, or platform exception text. |

An interrupted vault wait is not a command failure. The composer does not catch it and does not assign exit code 1.

## State transitions

```text
invocation
  -> unknown command, missing program, or options
       -> command failure (no file, no sign-in, no child)
  -> current directory manifest
       -> absent or rejected
            -> command failure (no sign-in, no child)
       -> accepted
            -> secret read
                 -> cancelled while waiting
                      -> interrupt propagates; no child; no value written
                 -> first failure
                      -> command failure; no values retained; no child
                 -> every mapping has a current value
                      -> child start
                           -> start failure -> command failure
                           -> child exits -> child result (that exit status)
```

The parent environment and working directory are the same at every terminal state as they were before the command.
