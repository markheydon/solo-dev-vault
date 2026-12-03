# Contributing

Solo Dev Vault is an open-source product repository. Read [GOALS.md](GOALS.md), [SCOPE.md](SCOPE.md), [CONVENTIONS.md](CONVENTIONS.md), [VERSIONING.md](VERSIONING.md), and [ROADMAP.md](ROADMAP.md) before non-trivial changes. For intended product behaviour and stack direction, see [docs/index.md](docs/index.md). Adopters use the published site at [markheydon.me.uk/solo-dev-vault](https://markheydon.me.uk/solo-dev-vault/).

## Development

Open the repo in a [Dev Container](.devcontainer/devcontainer.json) (VS Code, Cursor, or GitHub Codespaces) when you can. The image targets **.NET 10** and includes **Azure CLI** for `az login`. Aspire CLI, Docker-in-Docker, and Spec Kit are Dev Container tooling, not Solo Dev Vault product architecture.

On bare metal, install the **.NET 10 SDK** pinned in [`global.json`](global.json).

From the repository root:

```bash
bash scripts/verify-no-em-dash.sh
dotnet format SoloDevVault.slnx --verify-no-changes
dotnet build SoloDevVault.slnx -c Release -warnaserror
dotnet test SoloDevVault.slnx -c Release --no-build
```

For documentation-only or mixed changes, run `bash scripts/verify-no-em-dash.sh` to guard against em dashes in product-scope markdown.

## Validate `sv` as a contributor

Adopters install from [GitHub Releases](https://github.com/markheydon/solo-dev-vault/releases) using [Install `sv`](docs/how-to/install-sv.md). To smoke-test install scripts against a local build (identity `0.0.1`, no download):

```bash
./scripts/install-sv.sh --source /path/to/solo-dev-vault   # Linux
```

```powershell
.\scripts\Install-Sv.ps1 -Source C:\path\to\solo-dev-vault   # Windows
```

To run `sv run` once without installing to `PATH`, from the directory that contains `solo-vault.json`:

```bash
dotnet run --project <path-to>/src/SoloDevVault.Cli -- run <program> [arguments...]
```

Point `--project` at your Solo Dev Vault clone. You need Azure CLI sign-in and RBAC for the vault in the manifest.

## Documentation site

Consumer-facing pages live under `docs/` and publish from release tags. Authoring rules, local Jekyll preview, and publish mechanics are in [docs/README.md](docs/README.md) (excluded from the public site).

## Pull requests

Follow [plan/PULL_REQUEST_POLICY.md](plan/PULL_REQUEST_POLICY.md) and [plan/LABEL_STRATEGY.md](plan/LABEL_STRATEGY.md).

By participating, you agree to [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).