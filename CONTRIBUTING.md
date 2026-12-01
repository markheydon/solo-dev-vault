# Contributing

Solo Vault is an open-source product repository. Read [GOALS.md](GOALS.md), [SCOPE.md](SCOPE.md), [CONVENTIONS.md](CONVENTIONS.md), [VERSIONING.md](VERSIONING.md), and [ROADMAP.md](ROADMAP.md) before non-trivial changes. For intended product behaviour and stack direction, see [docs/index.md](docs/index.md).

## Development

```bash
bash scripts/verify-no-em-dash.sh
dotnet format SoloVault.slnx --verify-no-changes
dotnet build SoloVault.slnx -c Release -warnaserror
dotnet test SoloVault.slnx -c Release --no-build
```

For documentation-only or mixed changes, run `bash scripts/verify-no-em-dash.sh` to guard against em dashes in product-scope markdown.

## Pull requests

Follow [plan/PULL_REQUEST_POLICY.md](plan/PULL_REQUEST_POLICY.md) and [plan/LABEL_STRATEGY.md](plan/LABEL_STRATEGY.md).

By participating, you agree to [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).