# Versioning policy

**Project:** Solo Dev Vault  
**Last updated:** 2026-12-03

---

## Overview

[Semantic Versioning 2.0.0](https://semver.org/) for public releases of the Solo Dev Vault CLI and any shipped packages.

Product planning documents (for example [GOALS.md](GOALS.md) and [SCOPE.md](SCOPE.md)) refer to **v1.0** as the Epic **E1** delivery (`sv run` plus install). The first finished GitHub Release is **`v1.0.0`**, shipping that E1 MVP described in [specs/sv-run-mvp/roadmap.md](specs/sv-run-mvp/roadmap.md). Draft documentation before the first publish referred to `v0.1.0`; no `v0.1.0` tag was published.

---

## Publishing

See [plan/RELEASE.md](plan/RELEASE.md). This repository creates **GitHub Releases** on `v*.*.*` tags and publishes four self-contained `sv` binaries plus `SHA256SUMS` per [ADR-0005](adr/adr-0005-install-sv.md) (roadmap slice R5). NuGet publishing for `sv` is not configured; adopters install with the published scripts instead.

---

## Revision History

| Date | Change | Reason |
| --- | --- | --- |
| 2026-12-01 | Solo Dev Vault versioning notes | Initial product statement |
| 2026-12-02 | First release `v0.1.0` vs product v1.0 wording | Pre-first-release documentation review |
| 2026-12-02 | First published tag is `v1.0.0` (Epic E1) | Align semver with product v1.0 at first release |
| 2026-12-03 | Patch release `v1.0.1` | GitHub repo rename to `solo-dev-vault` and install support path migration (ADR-0005 IMP-004) |