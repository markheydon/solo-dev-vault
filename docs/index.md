---
title: Home
layout: default
nav_order: 1
permalink: /
---

# Solo Dev Vault documentation

Solo Dev Vault helps developers run project commands with development credentials from **Azure Key Vault**, using a committed non-secret manifest and the **`sv run`** CLI.

Published site: [markheydon.me.uk/solo-dev-vault](https://markheydon.me.uk/solo-dev-vault/)

To change this repository or contribute code, see [CONTRIBUTING.md](https://github.com/markheydon/solo-dev-vault/blob/main/CONTRIBUTING.md) on GitHub.

## Start here

1. [Install `sv`](how-to/install-sv.md) on Windows, WSL, a Dev Container, or a Codespace
2. [Evaluate in a Dev Container](tutorial/evaluate-in-dev-container.md) - isolated try-out with a sample console app (optional before your own repo)
3. [Getting started](tutorial/getting-started.md) - clone a repo, `az login`, `sv run`
4. [Product model](explanation/product.md) - security posture and non-goals

This site matches the current finished `sv` release on [GitHub Releases](https://github.com/markheydon/solo-dev-vault/releases).

## Documentation map

| Document | Type | Audience |
| --- | --- | --- |
| [Evaluate in a Dev Container](tutorial/evaluate-in-dev-container.md) | Tutorial | End-to-end try-out in a Dev Container |
| [Getting started](tutorial/getting-started.md) | Tutorial | First successful `sv run` |
| [Install `sv`](how-to/install-sv.md) | How-to | Put `sv` on your PATH |
| [Repository manifest](reference/repository-manifest.md) | Reference | Committed `solo-vault.json` contract |
| [Required secret reader](reference/required-secrets.md) | Reference | In-process Key Vault read API |
| [Child process host](reference/child-process-host.md) | Reference | Child-only environment assignments |
| [sv run](reference/sv-run.md) | Reference | CLI command behaviour and diagnostics |
| [Product model](explanation/product.md) | Explanation | Problem, principles, and planned commands |
| [Technology stack](explanation/tech-stack.md) | Explanation | Azure and .NET dependencies |

## Related links

- [README](https://github.com/markheydon/solo-dev-vault/blob/main/README.md) - repository overview
- [CONTRIBUTING.md](https://github.com/markheydon/solo-dev-vault/blob/main/CONTRIBUTING.md) - pull request expectations
- [SECURITY.md](https://github.com/markheydon/solo-dev-vault/blob/main/SECURITY.md) - reporting vulnerabilities
- [SUPPORT.md](https://github.com/markheydon/solo-dev-vault/blob/main/SUPPORT.md) - issues and discussions