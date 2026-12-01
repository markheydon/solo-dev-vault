---
title: Repository manifest
parent: Reference
nav_order: 1
---

# Repository manifest

Repositories that use Solo Vault commit **non-secret** configuration: which Azure Key Vault to use and how environment variable names map to Key Vault **secret names**. Secret **values** never belong in git.

**Status:** Filename and JSON schema are **not final** until slice R1 specify work lands. The shape below is illustrative only.

## Illustrative JSON

```json
{
  "vault": "mark-dev-secrets",
  "environment": {
    "FREEAGENT_CLIENT_ID": "freeagent-sandbox-client-id",
    "FREEAGENT_CLIENT_SECRET": "freeagent-sandbox-client-secret"
  }
}
```

| Field | Meaning |
| --- | --- |
| `vault` | Key Vault to read from (name or identifier TBD at specify time) |
| `environment` | Map from process environment variable name to Key Vault secret name |

Values in the `environment` map are **Key Vault secret names**, not secret values. The file is safe to commit.

## Related reading

- [Product model](../explanation/product.md) - principles and `sv run` workflow
- [sv-run-mvp roadmap](https://github.com/markheydon/solo-vault/blob/main/specs/sv-run-mvp/roadmap.md) - slice R1 manifest work