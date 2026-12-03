# Security

## Reporting vulnerabilities

Report security issues privately through [GitHub Security Advisories](https://github.com/markheydon/solo-dev-vault/security/advisories) for this repository, or contact the maintainer through GitHub if that channel is unavailable.

Do not open public issues for undisclosed vulnerabilities.

## Secrets in the repository

Do not commit secret values, API keys, or credentials. Repository manifests must map names only; values belong in Azure Key Vault.

## Product threat model

Solo Dev Vault is designed around controlled, ephemeral exposure of secrets (for example child-process environment variables under `sv run`). Values must not appear in git, configuration files, argv, shell history, logs, exceptions, telemetry, or casual diagnostics.

Read [docs/explanation/product.md](docs/explanation/product.md) (or [the published site](https://markheydon.me.uk/solo-dev-vault/explanation/product/)) for the full intended posture. The shipped `sv run` path (Epic E1) follows that model; report gaps through the private channel above.