---
title: Required secret reader
parent: Reference
nav_order: 2
---

# Required secret reader

Slice **R2** reads the **current** value of named secrets from one Azure Key Vault using the developer's existing Microsoft Entra identity. The library returns values in memory only; it does not read `solo-vault.json`, start a child process, or write secrets to disk, logs, or telemetry.

**Status:** Normative for slice R2. The public API matches [specs/002-read-required-secrets/spec.md](https://github.com/markheydon/solo-vault/blob/main/specs/002-read-required-secrets/spec.md). The `sv` CLI does not call this reader yet.

## Identity and vault

| Rule | Value |
| --- | --- |
| Sign-in | **Azure CLI only** (`az login`); see [ADR-0002](https://github.com/markheydon/solo-vault/blob/main/adr/adr-0002-read-required-secrets.md) |
| Vault reference | Short vault name (same rules as the manifest `vault` field) |
| Secret version | Current active value only (`GetSecretAsync` with no version id) |
| Authorisation | Existing Azure RBAC on the vault; no Solo Vault client secret |

The reader does not list secrets, create or update secrets, or change access policies.

## Naming rules

Vault and secret name strings use the same rules as [Repository manifest](repository-manifest.md#naming-rules). Environment variable names from the manifest are not used here; the caller passes Key Vault **secret names** in the order required.

Whitespace is not trimmed. Name failures return a fixed diagnostic and do not contact Azure.

## Public API

Namespace: `SoloVault.Secrets`. Types include:

| Type | Role |
| --- | --- |
| `RequiredSecretReader` | `ReadAsync(vaultName, secretNames, cancellationToken)` |
| `SecretReadOutcome` | `Succeeded` with ordered `CurrentSecretValue` entries, or `Failed` |
| `CurrentSecretValue` | `Name` and `Value`; `ToString()` is a fixed label and never includes the value |
| `SecretReadFailure` | `Kind`, `Message`, and optional `VaultName` / `SecretName` |

### Read order

1. Validate vault name and secret names. On failure, return `Failed` without signing in.
2. Prepare Azure CLI sign-in for the vault. On failure, return `Failed` without reading secrets.
3. Read each **distinct** secret name once, in first-seen order. Duplicate names in the request receive the same value again without an extra Key Vault call.
4. On the first read failure, stop and return `Failed` with **no** values, including any that were already retrieved.
5. When every name succeeds, return `Succeeded` with one entry per requested name, in request order.

Cancellation throws `OperationCanceledException`; it does not return an outcome.

Name failures and vault failures are outcomes, not thrown exceptions. The caller does not receive Azure SDK exception types.

### Failure messages

Failed reads use fixed UK English sentences defined in the spec diagnostics contract. Examples:

| Kind | Message (pattern) |
| --- | --- |
| Invalid vault or secret name | `The vault name check failed.` or `The secret name check failed.` |
| Not signed in | `Not signed in for vault '{vault}'.` |
| RBAC denied | `Not allowed to read '{secret}' in vault '{vault}'.` |
| No current value | `No current value for '{secret}' in vault '{vault}'.` |

Rejected name text never appears in the message. Secret values never appear in failure messages or in `CurrentSecretValue.ToString()`.

## Library behaviour

The parameterless `RequiredSecretReader` constructor uses `AzureCliCredential` and `Azure.Security.KeyVault.Secrets.SecretClient` internally. Unit tests substitute an internal gateway so `dotnet test` does not require `az login` or a vault.

Contributors can validate R2 with:

```bash
dotnet test SoloVault.slnx -c Release
```

An optional live check with `az login` and a real vault is described in [specs/002-read-required-secrets/quickstart.md](https://github.com/markheydon/solo-vault/blob/main/specs/002-read-required-secrets/quickstart.md); do not paste secret values into logs or issues.

## Related reading

- [Repository manifest](repository-manifest.md) - vault and secret naming in `solo-vault.json`
- [Child process host](child-process-host.md) - where a future `sv run` would apply fetched values
- [Product model](../explanation/product.md) - how R2 fits Epic E1 and `sv run`
- [ADR-0002: Read required secrets](https://github.com/markheydon/solo-vault/blob/main/adr/adr-0002-read-required-secrets.md) - credential and package choices
- [sv-run-mvp roadmap](https://github.com/markheydon/solo-vault/blob/main/specs/sv-run-mvp/roadmap.md) - slice R2 status in Epic E1