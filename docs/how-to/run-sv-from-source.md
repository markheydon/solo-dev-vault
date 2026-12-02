---
title: Run sv from source
parent: How-to
nav_order: 1
---

# Run `sv run` from source

**Contributors only.** Adopters should install `sv` with [Install `sv`](install-sv.md) and follow [Getting started](../tutorial/getting-started.md). This guide is for maintaining Solo Vault or exercising the CLI from a source checkout.

Use this guide when you run the `sv` assembly via `dotnet run` from a clone of this repository or of Solo Vault itself.

## When to use this guide

- You are a contributor or maintainer working on Solo Vault, or you are validating the CLI from a clone.
- You have already signed in with Azure CLI and can read the Key Vault named in your manifest when you exercise `sv run`.

For normative command behaviour and diagnostics, see [sv run](../reference/sv-run.md). For the committed manifest shape, see [Repository manifest](../reference/repository-manifest.md).

## Prerequisites

- **.NET 10 SDK** as pinned in [`global.json`](https://github.com/markheydon/solo-vault/blob/main/global.json).
- **Azure CLI** with an active sign-in (`az login`) and RBAC that allows reading the vault in `solo-vault.json`.
- **`solo-vault.json`** in the directory from which you invoke the command (the current working directory only; parent folders are not searched).

## Steps

1. Clone the repository that contains your manifest (or this repository if you are validating Solo Vault itself).

   ```bash
   git clone <repository-url>
   cd <repository>
   ```

2. Sign in to Azure if you have not already.

   ```bash
   az login
   ```

3. From the directory that contains `solo-vault.json`, run the CLI project. The words after `--` are passed to `RunCommand` as the `sv` arguments.

   ```bash
   dotnet run --project <path-to>/src/SoloVault.Cli -- run <program> [arguments...]
   ```

   When your working directory is another repo, point `--project` at your Solo Vault clone, for example:

   ```bash
   dotnet run --project ~/src/solo-vault/src/SoloVault.Cli -- run dotnet run
   ```

4. Confirm the child program exit code is what you expect and that your shell environment was not modified. Secret values exist only in the child process for its lifetime; see [exposure (FR-013)](../reference/sv-run.md#exposure-fr-013).

## Verification

- Run with a program that checks the mapped environment variables and exits 0 on success.
- Run `printenv` or equivalent in the parent shell before and after; mapped names should not appear in the parent.
- Deliberately break sign-in or a secret name and confirm exit code 1 with a diagnostic that names vault or secret, never a value.

## Troubleshooting

| Symptom | Likely cause |
| --- | --- |
| `There is no manifest in the current directory.` | `solo-vault.json` is missing from the process current directory, not only the repository root of another clone. |
| `The command is sv run.` | The first argument after `--` must be exactly `run`. |
| Secret reader error naming a vault or secret | Sign-in, RBAC, secret name, or vault reachability; fix Azure access rather than Solo Vault install. |
| Program start error after a successful read | Program name or PATH; on Windows, a name that resolves only to `.cmd` or `.bat` fails per the child host rules. |

Fresh-machine install on the PATH is slice **R5**; this guide will remain valid for contributors and early adopters who run from a clone.