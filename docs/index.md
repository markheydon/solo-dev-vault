---
title: Home
layout: default
nav_order: 1
permalink: /
---

# Solo Vault documentation

Documentation in this folder is for **developers evaluating or adopting Solo Vault** - not for internal agent or planning-only material.

Published site: [markheydon.me.uk/solo-vault](https://markheydon.me.uk/solo-vault/)

Engineering policy, release planning, and agent context live in the repository root ([`GOALS.md`](https://github.com/markheydon/solo-vault/blob/main/GOALS.md), [`SCOPE.md`](https://github.com/markheydon/solo-vault/blob/main/SCOPE.md), [`CONVENTIONS.md`](https://github.com/markheydon/solo-vault/blob/main/CONVENTIONS.md), [`ROADMAP.md`](https://github.com/markheydon/solo-vault/blob/main/ROADMAP.md)) and in [`plan/`](https://github.com/markheydon/solo-vault/tree/main/plan). Architectural decisions are in [`adr/`](https://github.com/markheydon/solo-vault/tree/main/adr). People changing this repository should start with [Contributor setup](contributing-setup.md).

## Start here

1. [Install `sv`](how-to/install-sv.md) on Windows, WSL, a Dev Container, or a Codespace
2. [Evaluate in a Dev Container](tutorial/evaluate-in-dev-container.md) - isolated try-out with a sample console app (optional before your own repo)
3. [Getting started](tutorial/getting-started.md) - clone a repo, `az login`, `sv run`
4. [Product model](explanation/product.md) - security posture and non-goals

The published documentation site is built from release tags (`v*.*.*`), aligned with the same tags that ship `sv` binaries. Pushes to `main` still build the site in CI without publishing. The first finished release is **`v1.0.0`** (Epic E1: `sv run` and install); see [VERSIONING.md](https://github.com/markheydon/solo-vault/blob/main/VERSIONING.md).

## Documentation map

| Document | Type | Audience |
| --- | --- | --- |
| [Evaluate in a Dev Container](tutorial/evaluate-in-dev-container.md) | Tutorial | End-to-end try-out in a Dev Container |
| [Getting started](tutorial/getting-started.md) | Tutorial | First successful `sv run` |
| [Install `sv`](how-to/install-sv.md) | How-to | Put `sv` on your PATH |
| [Run `sv` from source](how-to/run-sv-from-source.md) | How-to | Contributors validating the CLI from a clone |
| [Repository manifest](reference/repository-manifest.md) | Reference | Committed `solo-vault.json` contract |
| [Required secret reader](reference/required-secrets.md) | Reference | In-process Key Vault read API |
| [Child process host](reference/child-process-host.md) | Reference | Child-only environment assignments |
| [sv run](reference/sv-run.md) | Reference | CLI command behaviour and diagnostics |
| [Product model](explanation/product.md) | Explanation | Problem, principles, and planned commands |
| [Technology stack](explanation/tech-stack.md) | Explanation | Azure and .NET dependencies |
| [Contributor setup](contributing-setup.md) | How-to | Build, test, and publish this doc site |

## Related links

- [README](https://github.com/markheydon/solo-vault/blob/main/README.md) - repository overview
- [CONTRIBUTING.md](https://github.com/markheydon/solo-vault/blob/main/CONTRIBUTING.md) - pull request expectations
- [SECURITY.md](https://github.com/markheydon/solo-vault/blob/main/SECURITY.md) - reporting vulnerabilities
- [SUPPORT.md](https://github.com/markheydon/solo-vault/blob/main/SUPPORT.md) - issues and discussions