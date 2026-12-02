# Versioning policy

**Project:** Solo Vault  
**Last updated:** 2026-12-02

---

## Overview

[Semantic Versioning 2.0.0](https://semver.org/) for public releases of the Solo Vault CLI and any shipped packages.

Product planning documents (for example [GOALS.md](GOALS.md) and [SCOPE.md](SCOPE.md)) refer to **v1.0** as the Epic **E1** delivery (`sv run` plus install). That is scope language, not a promise that the first public tag is `v1.0.0`. The first finished GitHub Release is **`v0.1.0`**, shipping the E1 MVP described in [specs/sv-run-mvp/roadmap.md](specs/sv-run-mvp/roadmap.md).

---

## Publishing

See [plan/RELEASE.md](plan/RELEASE.md). This repository creates **GitHub Releases** on `v*.*.*` tags and publishes four self-contained `sv` binaries plus `SHA256SUMS` per [ADR-0005](adr/adr-0005-install-sv.md) (roadmap slice R5). NuGet publishing for `sv` is not configured; adopters install with the published scripts instead.

---

## Revision History

| Date | Change | Reason |
| --- | --- | --- |
| 2026-12-01 | Solo Vault versioning notes | Initial product statement |
| 2026-12-02 | First release `v0.1.0` vs product v1.0 wording | Pre-first-release documentation review |