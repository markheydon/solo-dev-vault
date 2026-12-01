---
title: Getting started
parent: Tutorial
nav_order: 1
---

# Getting started

This tutorial will walk through installing the `sv` CLI, signing in to Azure, adding a repository manifest, and running your first command with secrets injected into a child process.

**Status:** Epic E1 is not implemented yet. The steps below describe the **intended** MVP workflow.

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
- A committed `solo-vault.json` at the repository root mapping environment variables to Key Vault secret names (see [Repository manifest](../reference/repository-manifest.md); slice R1 is implemented in the library, not yet in the CLI)

## Read while you wait

- [Product model](../explanation/product.md) - full intended behaviour and security model
- [ROADMAP.md](https://github.com/markheydon/solo-vault/blob/main/ROADMAP.md) - Epic E1 delivery slices and status

When the CLI ships, this page will add install instructions, manifest examples, and a worked tutorial.