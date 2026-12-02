# Release runbook

Maintainer guide for tag-based GitHub Releases. Policy: [VERSIONING.md](../VERSIONING.md). Distribution layout: [ADR-0005](../adr/adr-0005-install-sv.md).

## Steps

1. Ensure `main` is green on CI.
2. Merge release changes.
3. Tag and push: `git tag v0.1.0 && git push origin v0.1.0`
4. Confirm the Release workflow publishes assets and the GitHub Releases page lists them.

## Published assets

Each finished tag (`vMAJOR.MINOR.PATCH` without a hyphenated prerelease suffix) attaches:

| Asset | Runtime identifier |
| --- | --- |
| `sv-linux-x64` | `linux-x64` |
| `sv-linux-arm64` | `linux-arm64` |
| `sv-win-x64.exe` | `win-x64` |
| `sv-win-arm64.exe` | `win-arm64` |
| `SHA256SUMS` | Digest file for all four binaries |

`SHA256SUMS` is UTF-8 text with one line per asset: lowercase SHA-256 hex, two spaces, then the asset file name (GNU `sha256sum` format).

Adopters install with the scripts and steps in [docs/how-to/install-sv.md](../docs/how-to/install-sv.md).