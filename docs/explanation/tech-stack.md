---
title: Technology stack
parent: Explanation
nav_order: 2
---

# Technology stack

This page describes what the repository uses today and what Epic E1 is expected to add. It does not fix implementation choices that remain open until specify time (see [Product model](product.md)).

## Today (library; CLI pending)

| Area | Choice |
| --- | --- |
| Language | C# on **.NET 10** (`net10.0`; SDK pinned in [`global.json`](https://github.com/markheydon/solo-vault/blob/main/global.json)) |
| Solution | [`SoloVault.slnx`](https://github.com/markheydon/solo-vault/blob/main/SoloVault.slnx) with [`src/SoloVault/`](https://github.com/markheydon/solo-vault/tree/main/src/SoloVault) and [`tests/SoloVault.Tests/`](https://github.com/markheydon/solo-vault/tree/main/tests/SoloVault.Tests) until E1 adds the CLI host |
| Product code | [`SoloVault.Manifest`](https://github.com/markheydon/solo-vault/tree/main/src/SoloVault/Manifest) (slice R1): read and validate root `solo-vault.json` without Azure; [`SoloVault.Secrets`](https://github.com/markheydon/solo-vault/tree/main/src/SoloVault/Secrets) (slice R2): read named Key Vault secrets via `AzureCliCredential`; [`SoloVault.ChildProcess`](https://github.com/markheydon/solo-vault/tree/main/src/SoloVault/ChildProcess) (slice R3): start one program with child-only environment assignments |
| Tests | **xUnit v3** with Microsoft.Testing.Platform; **NSubstitute** where mocks are needed; built-in `Assert` only |
| Quality | Warnings as errors; nullable reference types; UK English in docs and comments |
| Agents | [`AGENTS.md`](https://github.com/markheydon/solo-vault/blob/main/AGENTS.md), project skills under `.agents/skills/`, Cursor **dotnet-agent-skills** and Spec Kit skills per [`.cursor/settings.json`](https://github.com/markheydon/solo-vault/blob/main/.cursor/settings.json) |
| Feature planning | Spec Kit and `specs/` roadmaps; R1 manifest reader shipped in the library; `sv` CLI not yet |
| CI | Build, test, format verify, em dash check, and documentation site build on pull requests and `main` |

## Intended (Epic E1 and beyond)

| Area | Direction |
| --- | --- |
| Product shape | Cross-platform **CLI** (`sv`) for developer secret workflow, not a hosted API or password manager |
| Secret store | **Azure Key Vault** as the only backend for secret **values** in v1 |
| Identity | **Microsoft Entra ID**; local dev expects a signed-in Azure identity (typically `az login`) |
| Authorisation | **Azure RBAC** on Key Vault; the tool should not exceed the signed-in user's existing permissions |
| SDKs | **Azure.Identity** and **Azure.Security.KeyVault.Secrets** (slice R2 pins versions in `Directory.Packages.props`); R2 uses **`AzureCliCredential` only** for reads |
| Distribution | Installable `sv` on Windows, WSL/Linux, Dev Containers, and GitHub Codespaces (slice R5) |
| Future UI | Optional Blazor app later, sharing core services with the CLI; not v1 |

## Development environments

The [Dev Container](https://github.com/markheydon/solo-vault/blob/main/.devcontainer/devcontainer.json) targets .NET 10 and agent-oriented tooling. It includes **Azure CLI** so `az login` works inside the container, which matches the intended MVP developer flow.

The container also includes **Aspire CLI**, **Docker-in-Docker**, and **Spec Kit** features. They support optional orchestration experiments and `specs/` specify work; they are not Solo Vault product architecture. Trimming them is a separate decision if the Dev Container should shrink later.

For HTTPS when the Dev Container runs on WSL, [`scripts/export-dev-cert-for-windows-host.sh`](https://github.com/markheydon/solo-vault/blob/main/scripts/export-dev-cert-for-windows-host.sh) can export the ASP.NET dev cert for a Windows browser.

## Open design questions (not decided in docs)

- CLI parsing approach (framework versus minimal hand-rolled parser)
- Project split (`SoloVault.Cli`, `SoloVault.Core`, `SoloVault.Azure`, or simpler)
- Further Azure Identity sources beyond `AzureCliCredential` for local dev (Visual Studio, Azure PowerShell, and so on) without introducing `SOLOVAULT_CLIENT_SECRET` (R2 chose CLI-only sign-in; see ADR-0002)
- Resource tag names for vault discovery (Epic E2)
- Multi-profile manifest layout and `sv init` prompt flow (follow schema from slice R1; slices R13 and R14)

Implementation should follow [ROADMAP.md](https://github.com/markheydon/solo-vault/blob/main/ROADMAP.md) slices and an ADR when architecture is committed.