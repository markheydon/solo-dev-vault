# Versioning policy

**Project:** Solo Vault  
**Last updated:** 2026-12-01

---

## Overview

[Semantic Versioning 2.0.0](https://semver.org/) for public releases of the Solo Vault CLI and any shipped packages.

---

## Publishing

See [plan/RELEASE.md](plan/RELEASE.md). This repository creates **GitHub Releases** on `v*.*.*` tags and publishes four self-contained `sv` binaries plus `SHA256SUMS` per [ADR-0005](adr/adr-0005-install-sv.md) (roadmap slice R5). NuGet publishing for `sv` is not configured; adopters install with the published scripts instead.

---

## Revision History

| Date | Change | Reason |
| --- | --- | --- |
| 2026-12-01 | Solo Vault versioning notes | Initial product statement |