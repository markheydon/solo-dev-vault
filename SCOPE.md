# Scope

**Project:** Solo Dev Vault  
**Last updated:** 2026-12-02

---

## In Scope - v1.0 (Epic E1)

Epic **E1** in [ROADMAP.md](ROADMAP.md): slices **R1**–**R5**

- Repository manifest: non-secret map from environment variable names to Key Vault secret names, plus vault selection
- Read required secrets with the developer's Microsoft Entra identity under existing Azure RBAC
- Child process execution with injected environment variables; parent shell unchanged; child exit code preserved
- **`sv run`** combining discovery, fetch, inject, and execute
- Installable **`sv`** on supported dev environments

Success criterion: [specs/sv-run-mvp/roadmap.md](specs/sv-run-mvp/roadmap.md#mvp-success-criterion).

---

## Planned but not v1.0 (Epic E2)

Epic **E2**: secondary CLI (`doctor`, `set`, `list`, `init`, profiles, vault discovery, then lower-priority `get`, `sync`, `env`). Specify only after the dependencies in [specs/cli-operations/roadmap.md](specs/cli-operations/roadmap.md) are satisfied.

---

## Out of Scope

Do not implement without an explicit scope change (see also [ROADMAP.md](ROADMAP.md#outside-this-roadmap)):

- General password manager, browser extensions, encrypted local database, master-password infrastructure, custom cryptography
- Cloud-hosted Solo Dev Vault API or multi-user SaaS
- Blazor UI in v1
- Secret sharing or automatic rotation
- HashiCorp Vault, AWS Secrets Manager, GCP Secret Manager backends
- Elaborate Azure provisioning
- Using `sv run` for Azure-hosted production applications

---

## Revision History

| Date | Change | Reason |
| --- | --- | --- |
| 2026-12-01 | Solo Dev Vault product scope | Initial product statement |
| 2026-12-01 | Epic E2 command list aligned with roadmap (R12–R14) | Product review |
| 2026-12-02 | E1 delivery unchanged; first finished release is semver `v0.1.0` | Pre-first-release documentation review |
| 2026-12-02 | First finished release is semver `v1.0.0` | First GitHub Release |