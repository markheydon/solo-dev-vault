# Solo Dev Vault

Open-source developer secrets workflow around **Azure Key Vault** and **Microsoft Entra ID**. Secret values stay in Key Vault; repositories commit only **non-secret** maps from environment variable names to Key Vault secret names.

The first delivery is **`sv run`**: install `sv` from [GitHub Releases](https://github.com/markheydon/solo-dev-vault/releases), clone a repo, sign in to Azure, and run your app with credentials injected into a **child process** only. Install steps are in [docs/how-to/install-sv.md](docs/how-to/install-sv.md); to try everything in isolation, see [Evaluate in a Dev Container](docs/tutorial/evaluate-in-dev-container.md) (`samples/evaluation/`). Contributors see [CONTRIBUTING.md](CONTRIBUTING.md).

**Documentation site:** [markheydon.me.uk/solo-dev-vault](https://markheydon.me.uk/solo-dev-vault/) ([source](docs/)).

## v1 workflow

Install `sv` first ([how-to guide](docs/how-to/install-sv.md)), then:

```text
git clone <repository>
cd <repository>
az login
sv run dotnet run
```

## Documentation

| Resource | Purpose |
| --- | --- |
| [docs/index.md](docs/index.md) | Documentation index (Jekyll site source) |
| [docs/explanation/product.md](docs/explanation/product.md) | Product model, security, non-goals |
| [docs/explanation/tech-stack.md](docs/explanation/tech-stack.md) | Azure and .NET stack |
| [docs/how-to/install-sv.md](docs/how-to/install-sv.md) | Install published `sv` on PATH |
| [ROADMAP.md](ROADMAP.md) | Epics E1 (`sv run`) and E2 (CLI operations) |
| [GOALS.md](GOALS.md), [SCOPE.md](SCOPE.md) | Contributor and agent context |

## Development

With the .NET 10 SDK, or inside the [Dev Container](.devcontainer/devcontainer.json) (includes Azure CLI for `az login`):

```bash
bash scripts/verify-no-em-dash.sh
dotnet format SoloDevVault.slnx --verify-no-changes
dotnet build SoloDevVault.slnx -c Release -warnaserror
dotnet test SoloDevVault.slnx -c Release --no-build
```

Read [CONTRIBUTING.md](CONTRIBUTING.md) for pull request checks and context files.

## Repository layout

| Path | Purpose |
| --- | --- |
| `src/SoloDevVault/`, `src/SoloDevVault.Cli/`, `tests/SoloDevVault.Tests/` | Libraries (manifest, secrets, child process, run) and `sv` CLI host |
| `specs/` | Epic roadmaps; Spec Kit feature work when initialised |
| `docs/` | Product and stack documentation |
| `samples/evaluation/` | Dev Container workspace for evaluating `sv run` |
| `adr/` | Architectural decision records |
| `plan/` | Release and PR policy |
| `.agents/skills/` | Project agent skills |

## Licence

MIT - see [LICENSE](LICENSE).