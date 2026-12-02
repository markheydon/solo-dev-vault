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

Today the library also implements slice **R2** ([Required secret reader](../reference/required-secrets.md)): with `az login`, code can read current secret values by vault and secret name. Slice **R3** ([Child process host](../reference/child-process-host.md)) can start a program with caller-supplied environment assignments in the child only. Epic E1 still needs the `sv run` and install slices before the intended tutorial workflow works end to end.

## Read while you wait

- [Product model](../explanation/product.md) - full intended behaviour and security model
- [ROADMAP.md](https://github.com/markheydon/solo-vault/blob/main/ROADMAP.md) - Epic E1 delivery slices and status

When the CLI ships, this page will add install instructions, manifest examples, and a worked tutorial.