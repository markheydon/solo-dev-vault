---
title: Repository manifest
parent: Reference
nav_order: 1
---

# Repository manifest

Repositories that use Solo Vault commit **non-secret** configuration at the repository root in a file named `solo-vault.json`. The file names one Azure Key Vault and maps environment variable names to Key Vault **secret names**. Secret **values** never belong in git.

**Status:** Normative for slice R1. The shape matches [specs/001-repository-manifest/spec.md](https://github.com/markheydon/solo-vault/blob/main/specs/001-repository-manifest/spec.md).

## File identity

| Rule | Value |
| --- | --- |
| File name | `solo-vault.json` |
| Location | Repository root only |
| Encoding | UTF-8, with an optional leading byte order mark |
| Size | 1 to 65,536 bytes (empty is rejected when supplied) |

A missing file means there is no manifest for that root. That absence is not a rejection.

## Document shape

One JSON object. The only properties are `vault` and `environment`, in either order. No comments, no trailing commas, and duplicate keys at any object are rejected.

```json
{
  "vault": "mark-dev-secrets",
  "environment": {
    "FREEAGENT_CLIENT_ID": "freeagent-sandbox-client-id",
    "FREEAGENT_CLIENT_SECRET": "freeagent-sandbox-client-secret"
  }
}
```

| Property | JSON type | Meaning |
| --- | --- | --- |
| `vault` | string | Short vault name (not a URL, resource id, or secret value) |
| `environment` | object with at least one property | Each key is an environment variable name; each value is a string secret name |

Any other root property (for example `profiles` or tags) is rejected.

## Naming rules

Whitespace is not trimmed. Characters outside the allowed sets are rejected.

| Item | Allowed | Length | Shape |
| --- | --- | --- | --- |
| Vault name | ASCII letters, digits, hyphens | 3 to 24 | Starts with a letter. Ends with a letter or digit. No consecutive hyphens. |
| Secret name | ASCII letters, digits, hyphens | 1 to 127 | Consecutive hyphens and leading or trailing hyphens are allowed. |
| Environment variable name | ASCII letters, digits, underscores | 1 to 128 | Starts with a letter or underscore. |

Two environment variable names that differ only by ASCII letter case are rejected. Two secret names that differ only by ASCII letter case are rejected. Two mappings may share a secret name when the spelling is identical.

## Library behaviour

The `SoloVault.Manifest` namespace provides `RepositoryManifestReader` to parse bytes or read the root file. Rule failures return `ManifestOutcome.Rejected` with a fixed diagnostic; they do not throw. Checking a manifest does not contact Azure or read secret values.

## Related reading

- [Required secret reader](required-secrets.md) - slice R2 reads named secrets after manifest naming
- [Product model](../explanation/product.md) - principles and `sv run` workflow
- [ADR-0001: In-process repository manifest parser](https://github.com/markheydon/solo-vault/blob/main/adr/adr-0001-repository-manifest.md) - library design for R1
- [sv-run-mvp roadmap](https://github.com/markheydon/solo-vault/blob/main/specs/sv-run-mvp/roadmap.md) - slice R1 status in Epic E1