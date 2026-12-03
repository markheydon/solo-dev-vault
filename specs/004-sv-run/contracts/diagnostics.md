# Contract: `sv run` diagnostics

Sentences for [command.md](command.md). A completed failure writes exactly one of these lines to the error stream, then a newline. The success path writes no Solo Dev Vault line.

Sentences are UK English and do not use an em dash. They do not include a secret value, a token, an argument, file bytes, or platform exception text.

## Sentences introduced by this command

| When | Sentence |
| --- | --- |
| The first word is not `run` | `The command is sv run.` |
| There is no program name, or it is empty or whitespace only | `The program is missing.` |
| The program word begins with `-` | `This command does not accept options.` |
| `solo-vault.json` is not in the current directory | `There is no manifest in the current directory.` |

These four sentences are written before any sign-in and before any vault call. The missing-manifest sentence is also written before sign-in.

## Reused sentences

| When | Text |
| --- | --- |
| The manifest is present and rejected | `ManifestDiagnostic.Message` only. The rule and the site are the ones already fixed in [the manifest diagnostics](../../001-repository-manifest/contracts/diagnostics.md). Do not append the rule enum, the location enum, the path, or the rejected text. |
| A mapped secret cannot be read | `SecretReadFailure.Message` only. The kinds and the vault or secret names they may include stay as in [the secret diagnostics](../../002-read-required-secrets/contracts/diagnostics.md). The command does not add a second wording for "not signed in", "not allowed", "no current value", "vault could not be reached", or "secret could not be read". |
| The program cannot be started | `ChildRunFailure.Message` only. That sentence is the start sentence from [the child-process diagnostics](../../003-child-process-host/contracts/diagnostics.md). It may name the program. It does not include an argument or a secret value, and it does not call exit code 1 the program's status. |

A failure kind the child host can return for a blank program or a bad environment name is still printed as that host message and still exits 1. An accepted manifest and a program that already passed the invocation checks do not produce those kinds on the success path.

## Interrupt

A cancellation during the manifest read or the secret read is not a diagnostic. The composer writes no sentence for it and does not replace it with exit code 1.

## Leakage checks

- Invocation failures do not read the manifest, so they cannot echo its contents.
- Rejection, secret, and start lines are copied from the existing outcome messages. Those outcomes already omit values and platform text.
- The composer does not pass a secret value to the error writer, to an exception message, or to a file.
- The child may print a value itself. That stream is the child's. Solo Dev Vault does not add a copy.
