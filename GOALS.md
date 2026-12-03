# Goals

**Project:** Solo Dev Vault  
**Owner:** Mark Heydon  
**Last updated:** 2026-12-02

---

## Why This Exists

Developers need API keys, client secrets, and tokens across machines, WSL, Dev Containers, and Codespaces. Copying values from notes, exporting into the parent shell, or repeating `dotnet user-secrets set` is slow and error-prone. Solo Dev Vault aims to make **running** a repo with development credentials nearly frictionless while keeping values in **Azure Key Vault**, not in git or a proprietary Solo Dev Vault database.

---

## Goals for v1.0 (Epic E1)

- **G1:** Deliver **`sv run`** so a developer can `az login` and run a project command with required secrets in the **child process** only, using a committed non-secret repository manifest.
- **G2:** Authenticate with Microsoft Entra ID without a bootstrap secret (no `SOLODEVVAULT_CLIENT_SECRET` pattern).
- **G3:** Support Windows, WSL/Linux, Dev Containers, and GitHub Codespaces for the primary workflow.
- **G4:** Keep normal test suites runnable without real Azure credentials (unit tests with substitutes; optional integration tests separately).

---

## Success Looks Like

On a new development machine, after Solo Dev Vault is installed and Azure RBAC allows access:

```text
git clone <oss-repo-with-manifest>
cd <repo>
az login
sv run dotnet run
```

That experience is substantially easier and safer than storing credentials in a note or pasting into the shell.

---

## Kill Criteria

If `sv run` does not materially improve that workflow after Epic E1 is implemented, stop expanding scope and revisit whether the approach or Azure-only v1 assumption was wrong.

---

## What This Is NOT For

(See also: [SCOPE.md](SCOPE.md) and [ROADMAP.md](ROADMAP.md#outside-this-roadmap).)

- A general password manager, browser extension, or encrypted local secrets database
- Production runtime secret loading for Azure-hosted apps (use managed identities and platform mechanisms)
- Multi-cloud secret backends or a hosted Solo Dev Vault API in v1
- Blazor or other UI in v1

---

## Documentation audience

- **README** and **[docs/index.md](docs/index.md)** explain the product for visitors, evaluators, and adopters (published at [markheydon.me.uk/solo-dev-vault](https://markheydon.me.uk/solo-dev-vault/)).
- **[docs/README.md](docs/README.md)** is maintainer-only site authoring and is excluded from the published site.
- **GOALS**, **SCOPE**, **CONVENTIONS**, and **AGENTS** orient contributors and coding agents.

---

## Revision History

| Date | Change | Reason |
| --- | --- | --- |
| 2026-12-01 | Solo Dev Vault product goals | Initial product statement |
| 2026-12-02 | Documentation audience unchanged; first public release `v0.1.0` | Pre-first-release review |
| 2026-12-02 | First published release is `v1.0.0` (Epic E1) | Align semver with product v1.0 |