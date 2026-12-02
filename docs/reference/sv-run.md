---
title: sv run
parent: Reference
nav_order: 4
---

# sv run

The `sv run` command runs a program with mapped secrets in the child process only. In a directory that contains an accepted `solo-vault.json`, a developer runs `sv run` plus a program name and optional arguments. The program receives the current secret values under the environment variable names in that file. The parent shell is unchanged.

Other words on the command line (`--version`, unknown commands) follow the install contract before `run` is considered.

**Status:** Normative. `run` behaviour matches [specs/004-sv-run/spec.md](https://github.com/markheydon/solo-vault/blob/main/specs/004-sv-run/spec.md). Executable dispatch matches [specs/005-install-sv/contracts/command.md](https://github.com/markheydon/solo-vault/blob/main/specs/005-install-sv/contracts/command.md). The published binary is built from `src/SoloVault.Cli` (assembly name `sv`).

## Platforms

| Rule | Value |
| --- | --- |
| Primary targets | Windows and Linux (WSL, Dev Containers, and GitHub Codespaces run the Linux path) |
| Manifest | `solo-vault.json` in the process current directory only; parent directories are not searched |
| Program name | One executable; not a shell command line (no `cmd.exe /c` or `sh -c` unless the developer names that program) |
| Environment names | Matched with the same rules as the manifest and child host; case sensitivity follows the platform for the child environment block |
| Windows batch | Names that resolve only to `.cmd` or `.bat` fail to start with a fixed start sentence and exit code 1, per the child host rules |

## Executable dispatch

| Words after `sv` | Result |
| --- | --- |
| No words | Exit 1; `Solo Vault. Use sv run or sv --version.` |
| Exactly `--version` | Exit 0; one line `sv <release identity>` on standard output |
| First word not `run` and not exactly `--version` | Exit 1; `That command is not part of this install.` |

These rows do not read a manifest, start a program, or contact Azure.

## `sv run` invocation

| Words after `sv` | Result |
| --- | --- |
| `run` with no program, or whitespace-only program | Exit 1; `The program is missing.` |
| Program word begins with `-` | Exit 1; `This command does not accept options.` |
| No `solo-vault.json` in the current directory | Exit 1; `There is no manifest in the current directory.` |
| Rejected manifest | Exit 1; manifest diagnostic message only |
| Failed secret read | Exit 1; secret reader message only |
| Program cannot be started after a successful read | Exit 1; child host start sentence |

When the program starts and exits, the shell receives that exit status and Solo Vault writes nothing of its own.

## Composition

`RunCommand` in `SoloVault.Run` composes three existing types without redefining their contracts:

1. `RepositoryManifestReader` reads `solo-vault.json` in the current directory.
2. `RequiredSecretReader` reads mapped secret names in file order with the developer's Azure CLI sign-in.
3. `ChildProcessHost` starts the program with environment assignments visible to the child only.

See [Repository manifest](repository-manifest.md), [Required secret reader](required-secrets.md), and [Child process host](child-process-host.md) for library detail.

## Exposure (FR-013)

Secret values are placed **only in the program environment** for the life of that program. Anyone who can inspect that environment while it runs can read them. This is **deliberate short-lived exposure** rather than secure or invisible storage. The shell environment is unchanged. Solo Vault **does not keep** the values after the program exits.

## Development and install

Adopters install with [Install `sv`](../how-to/install-sv.md). Contributors run from source with [Run `sv` from source](../how-to/run-sv-from-source.md).

```bash
dotnet run --project src/SoloVault.Cli -- run <program> [arguments...]
```