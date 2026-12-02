# Solo Vault

Open-source developer secrets workflow around **Azure Key Vault** and **Microsoft Entra ID**. Secret values stay in Key Vault; repositories commit only **non-secret** maps from environment variable names to Key Vault secret names.

The first delivery is **`sv run`**: clone a repo, sign in to Azure, and run your app with credentials injected into a **child process** only. Slice **R4** ships the command in `src/SoloVault.Cli`; PATH install is slice **R5**. Until then, see [docs/how-to/run-sv-from-source.md](docs/how-to/run-sv-from-source.md).

**Documentation site:** [markheydon.me.uk/solo-vault](https://markheydon.me.uk/solo-vault/) ([source](docs/)).

## Intended MVP workflow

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
| [docs/explanation/tech-stack.md](docs/explanation/tech-stack.md) | Stack today vs Epic E1 |
| [ROADMAP.md](ROADMAP.md) | Epics E1 (`sv run`) and E2 (CLI operations) |
| [GOALS.md](GOALS.md), [SCOPE.md](SCOPE.md) | Contributor and agent context |

## Development

With the .NET 10 SDK, or inside the [Dev Container](.devcontainer/devcontainer.json) (includes Azure CLI for `az login`):

```bash
bash scripts/verify-no-em-dash.sh
dotnet format SoloVault.slnx --verify-no-changes
dotnet build SoloVault.slnx -c Release -warnaserror
dotnet test SoloVault.slnx -c Release --no-build
```

Read [CONTRIBUTING.md](CONTRIBUTING.md) for pull request checks and context files.

## Repository layout

| Path | Purpose |
| --- | --- |
| `src/SoloVault/`, `src/SoloVault.Cli/`, `tests/SoloVault.Tests/` | Library (`SoloVault.Manifest` R1; `SoloVault.Secrets` R2; `SoloVault.ChildProcess` R3; `SoloVault.Run` R4) and `sv` CLI host |
| `specs/` | Epic roadmaps; Spec Kit feature work when initialised |
| `docs/` | Product and stack documentation |
| `adr/` | Architectural decision records |
| `plan/` | Release and PR policy |
| `.agents/skills/` | Project agent skills |

## Licence

MIT - see [LICENSE](LICENSE).