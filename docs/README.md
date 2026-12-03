# Documentation source (maintainers)

Adopter-facing pages publish to [markheydon.me.uk/solo-dev-vault](https://markheydon.me.uk/solo-dev-vault/). The site homepage is [`index.md`](index.md). This file is **not** on the public site (see [`_config.yml`](_config.yml) `exclude`).

Contributors changing product behaviour read [GOALS.md](https://github.com/markheydon/solo-dev-vault/blob/main/GOALS.md), [SCOPE.md](https://github.com/markheydon/solo-dev-vault/blob/main/SCOPE.md), and [CONVENTIONS.md](https://github.com/markheydon/solo-dev-vault/blob/main/CONVENTIONS.md). Repository workflow is in [CONTRIBUTING.md](https://github.com/markheydon/solo-dev-vault/blob/main/CONTRIBUTING.md).

## Audience

| Reader | Where to work |
| --- | --- |
| Evaluators and adopters | Published pages under `docs/` (except this file and other excluded paths) |
| Contributors | This file, `CONTRIBUTING.md`, `plan/`, `adr/`, and root context files |

Adopter-facing pages should not duplicate delivery planning from `ROADMAP.md` or `specs/*/roadmap.md`; link contributors to those files here or in `CONTRIBUTING.md` instead.

## Adding a public page

Add YAML front matter to every new page:

```yaml
---
title: Page title
parent: Section name   # Tutorial, How-to, Reference, or Explanation
nav_order: 10
---
```

Use UK English spelling. Do not use the Unicode em dash (U+2014) in `docs/`; use spaced ASCII hyphen ` - ` for prose breaks (see [CONVENTIONS.md](https://github.com/markheydon/solo-dev-vault/blob/main/CONVENTIONS.md#documentation) and [`scripts/verify-no-em-dash.sh`](https://github.com/markheydon/solo-dev-vault/blob/main/scripts/verify-no-em-dash.sh)). Keep relative `.md` links between pages under `docs/`. Reference pages belong under `docs/reference/`.

## Local preview

No local Ruby or Jekyll install is required. From the repository root, use Docker or Podman:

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

## Production publish

Production publishes via the [Deploy documentation site](https://github.com/markheydon/solo-dev-vault/blob/main/.github/workflows/docs-pages.yml) workflow when a release tag `v*.*.*` is pushed, alongside the Release workflow. Pushes to `main` still build the site in CI but do not deploy to Pages. In repository settings, **Pages → Build and deployment → Source** must be **GitHub Actions**, not the legacy `/docs` Jekyll builder. The `github-pages` environment must allow tags matching `v*.*.*`. Maintainer checklist: [RELEASE.md](https://github.com/markheydon/solo-dev-vault/blob/main/plan/RELEASE.md).