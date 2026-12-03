# Roadmap: Solo Dev Vault

Solo Dev Vault is an open-source developer secrets workflow built around **Azure Key Vault** and **Microsoft Entra ID**. It does not replace a password manager or maintain a proprietary secrets database. Secret **values** stay in Key Vault; repositories may commit only **non-secret** configuration that maps environment variable names to Key Vault secret names and names the vault to use.

The first delivery is **Epic E1** (`sv run`): clone a repo, sign in to Azure, and run the application without copying credentials from notes or persisting them in the parent shell. **Epic E2** covers secondary CLI operations to design for later, not to ship in the MVP.

**Status legend**: planned · in-progress · done

## Core principles

- Actual secret values live in Azure Key Vault; Solo Dev Vault does not maintain its own database of values.
- Authentication uses Microsoft Entra ID wherever possible; avoid a "secret required to retrieve secrets" bootstrap.
- Prefer Azure RBAC over legacy Key Vault access policies for newly created vaults.
- Repository configuration may describe required secrets but must never contain their values.
- Support development on Windows, WSL/Ubuntu, Dev Containers, and GitHub Codespaces.
- Applications under `sv run` receive ordinary environment variables and need no Key Vault dependency.
- Limit secret exposure to the shortest practical lifetime; the CLI should remain useful outside .NET even though the initial implementation is .NET/C# oriented.
- Keep the first implementation deliberately small. A future Blazor UI may share core services with the CLI; it is not v1.

## Technology direction (headline)

[`SoloDevVault.slnx`](SoloDevVault.slnx) ships the `SoloDevVault` library (R1–R4: `SoloDevVault.Manifest`, `SoloDevVault.Secrets`, `SoloDevVault.ChildProcess`, `SoloDevVault.Run`), the `SoloDevVault.Cli` host (assembly name `sv`, slice R4), and `SoloDevVault.Tests`. Fresh-machine PATH install is slice R5. Testing defaults: xUnit v3, NSubstitute where needed, built-in asserts; unit tests must not require real Azure credentials.

## Epics

| Epic | Name | Intent | Depends on | Status | Sub-roadmap |
|------|------|--------|------------|--------|-------------|
| E1 | `sv run` (MVP) | Prove clone → `az login` → `sv run <cmd>` with secrets only in the child process | - | done | [specs/sv-run-mvp/roadmap.md](specs/sv-run-mvp/roadmap.md) |
| E2 | CLI operations | Secondary commands (`doctor`, `set`, `list`, `init`, profiles, vault discovery, then lower-priority `get`, `sync`, `env`) after the MVP foundation exists | E1 (at minimum slice R2; several slices also need R1 and/or R4) | planned | [specs/cli-operations/roadmap.md](specs/cli-operations/roadmap.md) |

On GitHub, pull requests for epic work use milestone [**E2: CLI operations**](https://github.com/markheydon/solo-dev-vault/milestone/2) (see [plan/PULL_REQUEST_POLICY.md](plan/PULL_REQUEST_POLICY.md)). Epic **E1** was delivered in releases **`v1.0.0`** and rename patch **`v1.0.1`**; its milestone is [closed](https://github.com/markheydon/solo-dev-vault/milestone/1).

Epic **E2** backlog is tracked on milestone 2 (issues [#8](https://github.com/markheydon/solo-dev-vault/issues/8)–[#16](https://github.com/markheydon/solo-dev-vault/issues/16), slices **R6**–**R14**). Suggested specify order is in [specs/cli-operations/roadmap.md](specs/cli-operations/roadmap.md). After **`v1.0.0`**, active product work pauses for **dogfooding** on real repositories; file field bugs with the bug report template. Pick an E2 issue when resuming delivery (Spec Kit specify, then implement).

Epic **E2** is not required for the MVP success criterion. E1 dependencies for each slice are **done** in `v1.0.0`.

## Slice index (global IDs)

Stable IDs **R1**–**R14** are defined in the epic sub-roadmaps. Do not renumber once a sub-spec references an ID.

| IDs | Epic | Sub-roadmap |
|-----|------|-------------|
| R1–R5 | E1 `sv run` (MVP) | [specs/sv-run-mvp/roadmap.md](specs/sv-run-mvp/roadmap.md) |
| R6–R14 | E2 CLI operations | [specs/cli-operations/roadmap.md](specs/cli-operations/roadmap.md) |

When a slice runs through Spec Kit, set its `Sub-spec` column in the epic roadmap to that feature directory and update `Status` as work progresses.

## Outside this roadmap

Do not open new slices for the following without an explicit scope change:

- General password manager, browser extensions, encrypted local database, master-password infrastructure, custom cryptography
- Cloud-hosted Solo Dev Vault API, multi-user SaaS
- Blazor UI in v1 (future UI is an interface over Azure, not another store)
- Secret sharing, automatic rotation
- HashiCorp Vault, AWS Secrets Manager, GCP Secret Manager backends
- Elaborate Azure provisioning
- Using `sv run` for Azure-hosted production applications (use platform mechanisms and managed identities instead)

## Revision

| Date | Change |
|------|--------|
| 2026-12-01 | Initial product roadmap decomposition (root + epics E1, E2) |
| 2026-12-01 | Epic E2 slices R12–R14 (`sv doctor`, `sv init`, profiles); `sv get` lower product priority |
| 2026-12-01 | Slice R1 repository manifest (library reader and normative `solo-vault.json` contract) |
| 2026-12-02 | Slice R3 child process host (`SoloDevVault.ChildProcess`) |
| 2026-12-02 | Slice R4 `sv run` (`SoloDevVault.Cli`, `SoloDevVault.Run`; install remains R5) |
| 2026-12-02 | Epic E1 done; slice R5 install `sv` (first finished release `v0.1.0`, draft docs) |
| 2026-12-02 | Epic E1 shipped as GitHub Release `v1.0.0` |
| 2026-12-02 | E1 milestone closed; E2 slices R6–R14 tracked as GitHub issues #8–#16; dogfooding-first |
| 2026-12-03 | Patch release `v1.0.1` (repo rename and install path migration) |