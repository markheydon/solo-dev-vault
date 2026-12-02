---
title: Getting started
parent: Tutorial
nav_order: 1
---

# Getting started

This tutorial describes the Epic E1 workflow: sign in to Azure, use a committed manifest, and run a program with secrets injected into a child process only.

**Status:** Slice **R4** implements `sv run` in `src/SoloVault.Cli`. Slice **R5** will add install on the PATH. Until then, run from source using [Run `sv` from source](../how-to/run-sv-from-source.md).

## Intended workflow

```text
git clone <repository-with-manifest>
cd <repository>
az login
sv run dotnet run
```

Prerequisites will include:

- A Microsoft Entra identity with Azure RBAC access to the Key Vault named in the manifest
- Azure CLI (`az login`) or equivalent credential for local development
- A committed `solo-vault.json` in the directory from which you run `sv` (often the repository root); see [Repository manifest](../reference/repository-manifest.md)

The `sv run` command composes the slice **R1** manifest reader, slice **R2** [required secret reader](../reference/required-secrets.md), and slice **R3** [child process host](../reference/child-process-host.md). See [sv run](../reference/sv-run.md) for invocation rules and exposure.

## Try it from a clone today

Follow [Run `sv` from source](../how-to/run-sv-from-source.md) to invoke:

```text
dotnet run --project <solo-vault-clone>/src/SoloVault.Cli -- run dotnet run
```

from the directory that contains your `solo-vault.json`.

## Read next

- [Product model](../explanation/product.md) - behaviour and security model
- [ROADMAP.md](https://github.com/markheydon/solo-vault/blob/main/ROADMAP.md) - Epic E1 slices **R1**–**R5**

When slice **R5** lands, this page will add PATH install steps and a fuller worked example.