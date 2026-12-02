---
title: Contributor setup
parent: Contributing
nav_order: 1
---

# Contributor setup

This guide is for developers **working on the Solo Vault repository**. Adopters should start with [Install `sv`](how-to/install-sv.md) and [Getting started](tutorial/getting-started.md).

## Context files

Read before non-trivial changes:

- [GOALS.md](https://github.com/markheydon/solo-vault/blob/main/GOALS.md)
- [SCOPE.md](https://github.com/markheydon/solo-vault/blob/main/SCOPE.md)
- [CONVENTIONS.md](https://github.com/markheydon/solo-vault/blob/main/CONVENTIONS.md)
- [VERSIONING.md](https://github.com/markheydon/solo-vault/blob/main/VERSIONING.md)
- [ROADMAP.md](https://github.com/markheydon/solo-vault/blob/main/ROADMAP.md)
- [AGENTS.md](https://github.com/markheydon/solo-vault/blob/main/AGENTS.md) (coding agents)

## Dev Container

Open the repo in a [Dev Container](https://github.com/markheydon/solo-vault/blob/main/.devcontainer/devcontainer.json) (VS Code, Cursor, or GitHub Codespaces). The image targets **.NET 10** and includes **Azure CLI** for `az login`, matching the intended MVP developer flow.

After the container is created:

```bash
dotnet build SoloVault.slnx -c Release -warnaserror
dotnet test SoloVault.slnx -c Release
```

The container also includes Aspire CLI, Docker-in-Docker, and Spec Kit for `specs/` work; they are Dev Container tooling, not Solo Vault product architecture.

## Prerequisites (bare-metal)

Install the **.NET 10 SDK** pinned in [`global.json`](https://github.com/markheydon/solo-vault/blob/main/global.json).

## Install `sv` (contributors)

Adopters install from [GitHub Releases](https://github.com/markheydon/solo-vault/releases) using [Install `sv`](how-to/install-sv.md). Smoke-test that flow in isolation with [Evaluate in a Dev Container](tutorial/evaluate-in-dev-container.md) (`samples/evaluation/`) without using the repository Dev Container above.

To validate install scripts against a local build (no download), use [Install from a clone](how-to/install-sv.md#install-from-a-clone-contributors) (`--source` / `-Source`). That path reports identity `0.0.1` and is for contributors only, not the adopter install flow.

## Build, format, and test

From the repository root:

```bash
bash scripts/verify-no-em-dash.sh
dotnet format SoloVault.slnx --verify-no-changes
dotnet build SoloVault.slnx -c Release -warnaserror
dotnet test SoloVault.slnx -c Release --no-build
```

Warnings fail the build (`-warnaserror`). CI runs the same checks on pull requests and `main`.

CI also enforces [no em dash](https://github.com/markheydon/solo-vault/blob/main/CONVENTIONS.md#documentation) in product-scope paths via [`scripts/verify-no-em-dash.sh`](https://github.com/markheydon/solo-vault/blob/main/scripts/verify-no-em-dash.sh). Run it before large doc edits.

## Pull requests

Follow [PULL_REQUEST_POLICY.md](https://github.com/markheydon/solo-vault/blob/main/plan/PULL_REQUEST_POLICY.md) and [LABEL_STRATEGY.md](https://github.com/markheydon/solo-vault/blob/main/plan/LABEL_STRATEGY.md). Participating contributors agree to [CODE_OF_CONDUCT.md](https://github.com/markheydon/solo-vault/blob/main/CODE_OF_CONDUCT.md).

## Documentation site

Consumer-facing docs live in [`docs/`](https://github.com/markheydon/solo-vault/tree/main/docs) and publish to GitHub Pages. Preview locally with Docker or Podman (no Ruby install):

```bash
./scripts/invoke-docs-site.sh serve     # live reload at http://127.0.0.1:4000/
./scripts/invoke-docs-site.sh preview   # static build + nginx at http://127.0.0.1:8080/
./scripts/invoke-docs-site.sh build     # production-parity output to docs/_site/
```

On WSL, use `127.0.0.1` rather than `localhost` (Podman binds IPv4 only).

On Windows (PowerShell):

```powershell
.\scripts\Invoke-DocsSite.ps1 serve
.\scripts\Invoke-DocsSite.ps1 preview
.\scripts\Invoke-DocsSite.ps1 build
```

The first run downloads the `ruby:3.3-bookworm` image and installs gems into `docs/vendor/` (gitignored). If the port is in use or Ctrl+C does not stop the server, run `./scripts/invoke-docs-site.sh stop`.

Production publishes via the [Deploy documentation site](https://github.com/markheydon/solo-vault/blob/main/.github/workflows/docs-pages.yml) workflow (GitHub Actions) when a release tag `v*.*.*` is pushed, alongside the Release workflow. Pushes to `main` still build the site in CI but do not deploy to Pages. In repository settings, **Pages → Build and deployment → Source** must be **GitHub Actions**, not the legacy `/docs` Jekyll builder. Maintainer checklist: [RELEASE.md](https://github.com/markheydon/solo-vault/blob/main/plan/RELEASE.md).

See [docs/README.md](https://github.com/markheydon/solo-vault/blob/main/docs/README.md) for the published URL.

## Adding a public docs page

Add YAML front matter to every new page:

```yaml
---
title: Page title
parent: Section name   # Tutorial, How-to, Reference, Explanation, or Contributing
nav_order: 10
---
```

Use UK English spelling. Do not use the Unicode em dash (U+2014) in `docs/`; use spaced ASCII hyphen ` - ` for prose breaks (see [CONVENTIONS.md](https://github.com/markheydon/solo-vault/blob/main/CONVENTIONS.md#documentation) and [`scripts/verify-no-em-dash.sh`](https://github.com/markheydon/solo-vault/blob/main/scripts/verify-no-em-dash.sh)). Keep relative `.md` links between pages under `docs/`. Reference pages belong under `docs/reference/`.

Adopter-facing pages should not duplicate delivery planning from `ROADMAP.md` or `specs/*/roadmap.md`; link contributors to those files from this guide instead.