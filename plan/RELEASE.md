# Release runbook

Maintainer guide for tag-based GitHub Releases. Policy: [VERSIONING.md](../VERSIONING.md). Distribution layout: [ADR-0005](../adr/adr-0005-install-sv.md).

## Steps

1. Ensure `main` is green on CI.
2. Merge release changes.
3. Tag and push: `git tag -s v1.0.1 -m "v1.0.1: Solo Dev Vault rename and install path migration" && git push origin v1.0.1`
4. Confirm the Release workflow publishes assets and the GitHub Releases page lists them.
5. Confirm **Deploy documentation site** (`.github/workflows/docs-pages.yml`) succeeded for the **same tag**. The public site is published from release tags only, not from every push to `main`.
6. Smoke check: open the published docs site (footer shows the tag when the deploy ran on a tag), run `sv --version` after a published install (expect `sv 1.0.1` for the current finished release), and optionally walk through [Evaluate in a Dev Container](../docs/tutorial/evaluate-in-dev-container.md).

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

Adopters install with the scripts and steps in [docs/how-to/install-sv.md](../docs/how-to/install-sv.md). The install script is fetched from the `main` branch URL in that guide; it downloads binaries from `releases/latest`. If a release changes the install contract, ship the script and documentation together in the tagged tree that receives the Pages deploy for that tag.

## `v1.0.1` (install paths)

Shipped after [ADR-0005](../adr/adr-0005-install-sv.md) **IMP-004** merged on `main`: support directories are `solo-dev-vault` / `SoloDevVault`; repeat install upgrades in place and migrates legacy `v1.0.0` receipts automatically.

**Release notes template (GitHub UI):**

- Repository and documentation URLs use **solo-dev-vault**.
- Re-run published install steps to upgrade; support files move with automatic migration from `v1.0.0` layouts.
- No change to `solo-vault.json` or `sv run` semantics.

## After `v1.0.1`

Epic **E1** is complete (`v1.0.0` plus rename patch `v1.0.1`). Use installed `sv` on real projects before starting Epic **E2** slice work. Raise bugs from the field with [`.github/ISSUE_TEMPLATE/bug_report.yml`](../.github/ISSUE_TEMPLATE/bug_report.yml). Planned E2 stories live on [milestone 2](https://github.com/markheydon/solo-dev-vault/milestone/2) (see [ROADMAP.md](../ROADMAP.md)).