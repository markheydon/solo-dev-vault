---
title: Evaluate in a Dev Container
parent: Tutorial
nav_order: 2
---

# Evaluate in a Dev Container

This tutorial walks through a **self-contained** evaluation: install published `sv` inside a Dev Container, create a minimal .NET console app, and run it with a secret from **your** Azure Key Vault. Your host shell never receives the secret value.

## What you will learn

- Install `sv` from the newest finished GitHub Release inside a container
- Add a repository manifest and read secrets via environment variables only
- See the difference between plain `dotnet run` and `sv run dotnet run`

## Before you start

You need:

- A **finished** Solo Dev Vault release on GitHub (install uses `releases/latest`; see [Install `sv`](../how-to/install-sv.md)). Until a release exists, install reports `The release cannot be obtained.`
- An Azure subscription and a Key Vault you can read with your Microsoft Entra identity (Key Vault Secrets User or equivalent RBAC)
- At least one secret in that vault to map in the manifest
- Git, and VS Code, Cursor, or GitHub Codespaces with the Dev Containers extension

You do **not** need Solo Dev Vault cloned to build the product. You clone the repository only to open the evaluation workspace under `samples/evaluation/`.

## Step 1 - Open the evaluation workspace

1. Clone [solo-dev-vault](https://github.com/markheydon/solo-dev-vault) (a release tag or `main` is fine; the live docs site is published from release tags).

   ```bash
   git clone https://github.com/markheydon/solo-dev-vault.git
   ```

2. Open the folder `solo-dev-vault/samples/evaluation` in your editor.

3. Run **Dev Containers: Reopen in Container** (or the equivalent for Codespaces).

   Post-create downloads [install-sv.sh](https://github.com/markheydon/solo-dev-vault/blob/main/scripts/install-sv.sh) and installs `sv` under `$HOME/.local/bin`.

4. Open a **new terminal** in the container and confirm:

   ```bash
   sv --version
   ```

   Expect one line such as `sv 1.0.0`, matching the current finished release.

If `sv` is not found by name, confirm `$HOME/.local/bin` is on `PATH` in the new terminal. See [Install `sv`](../how-to/install-sv.md).

## Step 2 - Create the sample app

Work in the evaluation workspace root (the directory that contains `.devcontainer/`), not inside `app/` alone.

1. Create a console project:

   ```bash
   dotnet new console -n SvSample
   cd SvSample
   ```

2. Add `solo-vault.json` in **this** directory (the same directory you will use when you run `sv`). Use the shape from [Repository manifest](../reference/repository-manifest.md). Replace vault and secret names with yours:

   ```json
   {
     "vault": "your-vault-name",
     "environment": {
       "MY_SECRET": "your-key-vault-secret-name"
     }
   }
   ```

   You can copy [solo-vault.json.example](https://github.com/markheydon/solo-dev-vault/blob/main/samples/evaluation/app/solo-vault.json.example) and edit it.

3. Set `Program.cs` to read the variable you mapped (match the manifest key):

   ```csharp
   var value = Environment.GetEnvironmentVariable("MY_SECRET");

   if (value is null)
   {
       Console.Error.WriteLine("MY_SECRET is not set.");
       return 1;
   }

   Console.WriteLine(value);
   return 0;
   ```

4. Verify **without** Solo Dev Vault:

   ```bash
   dotnet run
   ```

   Expected:

   ```text
   MY_SECRET is not set.
   ```

   That confirms the app does not load Key Vault by itself.

## Step 3 - Sign in to Azure and run with `sv`

1. Sign in with the Azure CLI (required for secret reads; see [Required secret reader](../reference/required-secrets.md)):

   ```bash
   az login
   ```

2. From the same directory as `solo-vault.json`:

   ```bash
   sv run dotnet run
   ```

   Expected: the program prints the **current** secret value from Key Vault, for example:

   ```text
   (your secret value appears here)
   ```

   Your shell environment is unchanged when `sv` exits. Only the child process had the value ([exposure](../reference/sv-run.md#exposure-fr-013)).

## Troubleshooting

| Symptom | Likely cause | What to do |
| --- | --- | --- |
| `The release cannot be obtained.` during post-create | No finished GitHub Release yet | Wait for a `v*.*.*` release on [GitHub Releases](https://github.com/markheydon/solo-dev-vault/releases) |
| `There is no manifest in the current directory.` | `solo-vault.json` is not in the cwd | `cd` to the project folder that contains the manifest |
| `Not signed in for vault '…'.` | Azure CLI not signed in | Run `az login` in this container |
| `Not allowed to read '…' in vault '…'.` | RBAC | Grant your identity read access to that secret |
| `MY_SECRET is not set.` under `sv run` | Manifest env name does not match code, or read failed earlier | Check names; run `sv run` again and read the diagnostic line |
| Old `sv` version | Earlier install | Re-run install steps in [Install `sv`](../how-to/install-sv.md#upgrade) |

## Next steps

- [Getting started](getting-started.md) for the usual flow on a repository that already has a manifest
- [Install `sv`](../how-to/install-sv.md) on your host machine
- [Product model](../explanation/product.md) for principles and security posture