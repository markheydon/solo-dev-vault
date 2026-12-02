---
title: Technology stack
parent: Explanation
nav_order: 2
---

# Technology stack

What Solo Vault is built on and how it talks to Azure. Product behaviour and security rules are in [Product model](product.md). Repository build and test commands are in [Contributor setup](../contributing-setup.md).

## Product shape

| Area | Choice |
| --- | --- |
| Interface | Cross-platform **`sv` CLI** for local and development secret workflow (not a hosted API or password manager) |
| Secret store | **Azure Key Vault** as the only backend for secret **values** in v1 |
| Identity | **Microsoft Entra ID**; local development expects a signed-in Azure identity (typically `az login`) |
| Authorisation | **Azure RBAC** on Key Vault; the tool does not exceed the signed-in user's existing permissions |
| Repository config | Committed **`solo-vault.json`** maps environment variable names to Key Vault secret names |
| Runtime for apps | Child programs receive ordinary environment variables; they do not need Key Vault SDKs |

## Implementation (open source)

| Area | Choice |
| --- | --- |
| Language | C# on **.NET 10** (`net10.0`; SDK pinned in [`global.json`](https://github.com/markheydon/solo-vault/blob/main/global.json)) |
| Libraries | `SoloVault.Manifest`, `SoloVault.Secrets`, `SoloVault.ChildProcess`, and `SoloVault.Run` (composition for `sv run`) |
| CLI | `src/SoloVault.Cli` (assembly name **`sv`**) |
| Azure SDKs | **Azure.Identity** and **Azure.Security.KeyVault.Secrets**; reads use **`AzureCliCredential`** (see [ADR-0002](https://github.com/markheydon/solo-vault/blob/main/adr/adr-0002-read-required-secrets.md)) |
| Distribution | Install scripts put published release binaries on the PATH (see [Install `sv`](../how-to/install-sv.md)) |

## Platforms

Solo Vault targets **Windows** and **Linux** (including WSL, Dev Containers, and GitHub Codespaces on the Linux path). Install once per environment; Windows and WSL do not share the same binary location.

## Planned but not in v1

A future optional Blazor UI may share core services with the CLI. Additional CLI commands (`doctor`, `set`, `list`, profiles, and similar) are described in [Product model](product.md) as post-v1 ideas, not committed behaviour.

## Open design questions

- Further Azure Identity sources beyond `AzureCliCredential` for local dev without a Solo Vault client secret (see [ADR-0002](https://github.com/markheydon/solo-vault/blob/main/adr/adr-0002-read-required-secrets.md))
- Vault discovery and multi-profile manifest layout for future commands

Contributors track decisions in [`adr/`](https://github.com/markheydon/solo-vault/tree/main/adr) and [`ROADMAP.md`](https://github.com/markheydon/solo-vault/blob/main/ROADMAP.md); those files are not part of the published adopter narrative on this site.