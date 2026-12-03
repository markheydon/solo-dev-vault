# Contract: `sv` entry

Executable contract for [data-model.md](../data-model.md). Install text is [install.md](install.md). `sv run` after dispatch stays [the R4 command contract](../../004-sv-run/contracts/command.md). There is no HTTP surface.

## Executable

| Item | Value |
| --- | --- |
| Project | `src/SoloDevVault.Cli` |
| Assembly name | `sv` |
| Dispatch | `SoloDevVault.Run.SvEntry` |
| Release line | `sv ` plus the assembly informational version |

`Program.cs` reads the informational version, calls `SvEntry`, and returns that integer. It passes `CancellationToken.None`. It does not catch exceptions. It does not register a cancel-key handler. It constructs `RepositoryManifestReader`, `RequiredSecretReader`, and `ChildProcessHost` only when `SvEntry` invokes the run delegate.

Local builds set informational version `1.0.0+source`. A release build sets it from the tag with the leading `v` removed.

## Dispatch

```text
ExecuteAsync(arguments, output, error, releaseIdentity, run, cancellationToken) -> Task<int>
```

| Parameter | Rule |
| --- | --- |
| `arguments` | Words after the executable. Null is treated as no words. |
| `output` | Standard output. Only `--version` writes here. |
| `error` | Standard error. Bare and unknown invocations write one line here. |
| `releaseIdentity` | Informational version text, already without a `v` prefix. |
| `run` | Called only when the first word is exactly `run`. The console passes `RunCommand.ExecuteAsync`. |
| `cancellationToken` | Passed through to `run`. Ignored for the other branches. |

Checks use ordinal comparison and stop at the first match.

| Invocation | Exit | Stream | Text |
| --- | --- | --- | --- |
| No words | 1 | Error | `Solo Dev Vault. Use sv run or sv --version.` |
| One word, exactly `--version` | 0 | Output | `sv <releaseIdentity>` |
| First word exactly `run` | The R4 result | The R4 streams | The R4 sentences. This entry writes nothing of its own. |
| Any other invocation, including `--version` with extra words, `--help`, and `doctor` | 1 | Error | `That command is not part of this install.` |

`--Version`, `version`, and `-v` are unknown commands.

These branches do not look for a manifest, start a program, contact Azure, or read the current directory.

## What `sv run` still does

When the first word is `run`, behaviour is the R4 contract, including:

- a missing program, a whitespace program, and a program that begins with `-`
- the manifest, secret, and child order
- child-only secret exposure and an unchanged parent shell
- exit code 1 when the program does not start, and the child status when it does

`sv run --version` is the R4 options sentence, because the program word begins with `-`. It is not this slice’s version line.

## Exit codes for this slice’s branches

| Completed outcome | Process exit code |
| --- | --- |
| `--version` | 0 |
| Bare invocation or unknown command | 1 |
| `sv run` | The R4 exit code |

## Streams

Version text is a single line on standard output. Bare and unknown text is a single line on standard error. None of those lines contain a secret value, a token, a vault name, or a secret name.
