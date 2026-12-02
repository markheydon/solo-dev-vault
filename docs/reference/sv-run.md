---
title: sv run
parent: Reference
nav_order: 4
---

# sv run

Slice **R4** is the `sv run` command. In a directory that contains an accepted `solo-vault.json`, a developer runs `sv run` plus a program name and optional arguments. The program receives the current secret values under the environment variable names in that file. The parent shell is unchanged.

**Status:** Normative for slice R4. The executable is `src/SoloVault.Cli` (assembly name `sv`). Behaviour matches [specs/004-sv-run/spec.md](https://github.com/markheydon/solo-vault/blob/main/specs/004-sv-run/spec.md).

## Platforms

| Rule | Value |
| --- | --- |
| Primary targets | Windows and Linux (WSL, Dev Containers, and GitHub Codespaces run the Linux path) |
| Manifest | `solo-vault.json` in the process current directory only; parent directories are not searched |
| Program name | One executable; not a shell command line (no `cmd.exe /c` or `sh -c` unless the developer names that program) |
| Environment names | Matched with the same rules as the manifest and child host; case sensitivity follows the platform for the child environment block |
| Windows batch | Names that resolve only to `.cmd` or `.bat` fail to start with a fixed start sentence and exit code 1, per the child host rules |

## Invocation

| Words after `sv` | Result |
| --- | --- |
| First word not exactly `run` | Exit 1; `The command is sv run.` |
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

See [Repository manifest](repository-manifest.md), [Required secret reader](required-secrets.md), and [Child process host](child-process-host.md) for slice detail.

## Exposure (FR-013)

Secret values are placed **only in the program environment** for the life of that program. Anyone who can inspect that environment while it runs can read them. This is **deliberate short-lived exposure** rather than secure or invisible storage. The shell environment is unchanged. Solo Vault **does not keep** the values after the program exits.

## Development invocation

```bash
dotnet run --project src/SoloVault.Cli -- run <program> [arguments...]
```

Fresh-machine install of `sv` on the PATH is slice R5.