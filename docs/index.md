---
title: Home
layout: default
nav_order: 1
permalink: /
---

# Solo Vault documentation

Documentation in this folder is for **developers evaluating or adopting Solo Vault** - not for internal agent or planning-only material.

Published site: [markheydon.me.uk/solo-vault](https://markheydon.me.uk/solo-vault/)

Internal engineering policy lives in the repository root ([`GOALS.md`](https://github.com/markheydon/solo-vault/blob/main/GOALS.md), [`SCOPE.md`](https://github.com/markheydon/solo-vault/blob/main/SCOPE.md), [`CONVENTIONS.md`](https://github.com/markheydon/solo-vault/blob/main/CONVENTIONS.md)) and in [`plan/`](https://github.com/markheydon/solo-vault/tree/main/plan). Architectural decisions are in [`adr/`](https://github.com/markheydon/solo-vault/tree/main/adr).

Slice **R4** ships `sv run` via `src/SoloVault.Cli`. Other `sv` commands remain deferred.

## Documentation map

| Document | Type | Audience |
| --- | --- | --- |
| [Getting started](tutorial/getting-started.md) | Tutorial | MVP workflow; R4 shipped, R5 install pending |
| [Run `sv` from source](how-to/run-sv-from-source.md) | How-to | Invoke `sv run` via `dotnet run` until R5 |
| [Repository manifest](reference/repository-manifest.md) | Reference | Committed non-secret configuration (`solo-vault.json`) |
| [Required secret reader](reference/required-secrets.md) | Reference | In-process Key Vault read API (slice R2) |
| [Child process host](reference/child-process-host.md) | Reference | Run a command with child-only environment assignments (slice R3) |
| [sv run](reference/sv-run.md) | Reference | Run a program with mapped secrets in the child only (slice R4) |
| [Product model](explanation/product.md) | Explanation | Product model, security posture, and roadmap context |
| [Technology stack](explanation/tech-stack.md) | Explanation | Stack today vs Epic E1 |
| [Contributor setup](contributing-setup.md) | How-to | Contributors cloning this repository |

## Writing a page

Add YAML front matter to every new page:

```yaml
---
title: Page title
parent: Section name   # Tutorial, How-to, Reference, Explanation, or Contributing
nav_order: 10
---
```

Use UK English spelling. Do not use the Unicode em dash (U+2014) in `docs/`; use spaced ASCII hyphen ` - ` for prose breaks (see [CONVENTIONS.md](https://github.com/markheydon/solo-vault/blob/main/CONVENTIONS.md#documentation) and [`scripts/verify-no-em-dash.sh`](https://github.com/markheydon/solo-vault/blob/main/scripts/verify-no-em-dash.sh)). Keep relative `.md` links between pages under `docs/`. Reference pages belong under `docs/reference/`.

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

Production publishes via the [Deploy documentation site](../../.github/workflows/docs-pages.yml) workflow (GitHub Actions). After merge to `main`:

1. Repository **Settings → Pages**: Source = **GitHub Actions** (not the legacy `/docs` branch builder).
2. Custom domain **markheydon.me.uk** with path prefix **/solo-vault** (same pattern as [freeagent-dotnet](https://github.com/markheydon/freeagent-dotnet)).
3. GitHub creates the `github-pages` environment on first deploy if needed.

## Related links

- [README](https://github.com/markheydon/solo-vault/blob/main/README.md) - repository overview
- [ROADMAP.md](https://github.com/markheydon/solo-vault/blob/main/ROADMAP.md) - epics and delivery slices
- [SECURITY.md](https://github.com/markheydon/solo-vault/blob/main/SECURITY.md) - reporting vulnerabilities
- [SUPPORT.md](https://github.com/markheydon/solo-vault/blob/main/SUPPORT.md) - issues and discussions