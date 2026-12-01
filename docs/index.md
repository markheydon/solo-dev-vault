# Solo Vault documentation

Repository visitors and contributors land on [README.md](../README.md) first. This folder holds longer-form **product and stack** explanation for evaluators, adopters, and contributors who need more than the README summary.

| Document | Type | Audience |
| --- | --- | --- |
| [product.md](product.md) | Explanation | Product model, security posture, and roadmap context |
| [tech-stack.md](tech-stack.md) | Explanation | Contributors and agents planning implementation |

Contributor process and coding rules live in [CONTRIBUTING.md](../CONTRIBUTING.md), [CONVENTIONS.md](../CONVENTIONS.md), and [AGENTS.md](../AGENTS.md), not in this folder.

## Roadmap and epics

Delivery planning lives outside `docs/`:

- [ROADMAP.md](../ROADMAP.md)
- [specs/sv-run-mvp/roadmap.md](../specs/sv-run-mvp/roadmap.md) (Epic E1, `sv run`)
- [specs/cli-operations/roadmap.md](../specs/cli-operations/roadmap.md) (Epic E2, post-MVP CLI)

The CLI and Azure integration described in product.md are **intended** behaviour. They are not implemented in the repository until Epic E1 slices land.