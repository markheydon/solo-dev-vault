---
title: Getting started
parent: Tutorial
nav_order: 1
---

# Getting started

This tutorial describes the v1 workflow after `sv` is on your PATH: clone an application repository, sign in to Azure, and run a program with secrets injected into a child process only.

## Install `sv` first

Install `sv` for your environment before you clone an application repository. You do **not** clone Solo Dev Vault to obtain the command.

| Environment | Guide |
| --- | --- |
| Windows, WSL, Dev Container, or Codespace | [Install `sv`](../how-to/install-sv.md) |

After install, open a **new terminal** and confirm:

```bash
sv --version
```

You do not need the .NET SDK, Azure CLI, or git for that step. Install only needs a normal shell and a network connection.

## Intended workflow

```text
(sv already installed via published steps)
git clone <repository-with-manifest>
cd <repository>
az login
sv run dotnet run
```

Prerequisites for `sv run`:

- A Microsoft Entra identity with Azure RBAC access to the Key Vault named in the manifest
- Azure CLI (`az login`) or equivalent credential for local development
- The .NET SDK when the program is `dotnet run`
- A committed `solo-vault.json` in the directory from which you run `sv` (often the repository root); see [Repository manifest](../reference/repository-manifest.md)

The `sv run` command reads the manifest, fetches secrets via the [required secret reader](../reference/required-secrets.md), and starts your program through the [child process host](../reference/child-process-host.md). See [sv run](../reference/sv-run.md) for invocation rules and exposure.

## Read next

- [Evaluate in a Dev Container](evaluate-in-dev-container.md) - try Solo Dev Vault in an isolated Dev Container before using your own repository
- [Product model](../explanation/product.md) - behaviour and security model
- [sv run](../reference/sv-run.md) - diagnostics and platform rules