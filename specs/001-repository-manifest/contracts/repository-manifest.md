# Contract: `solo-vault.json`

The file a repository commits. Normative rules are in [spec.md](../spec.md). This contract is the shape checkers and reviewers share.

## Identity

- File name: `solo-vault.json`
- Place: repository root
- Encoding: UTF-8. A leading byte order mark (`EF BB BF`) is allowed and is not part of the JSON text.
- Size: 1 to 65,536 bytes. Zero bytes is empty and is rejected. More than 65,536 bytes is rejected.
- No other filename or directory is a manifest.

A missing file is not an instance of this contract. Callers treat that as no manifest. See [library.md](library.md).

## Document

One JSON object. No comments. No trailing commas. Duplicate keys at any object are rejected. Property names are case-sensitive. The only properties are `vault` and `environment`, in either order.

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
| `vault` | string | Short vault name. Not a URL, resource id, connection string, or secret value. |
| `environment` | object with at least one property | Each key is an environment variable name. Each value is a string secret name. |

Any other property, including `profiles` or a tags field, rejects the file. `vault` or a mapping value that is null, a number, a boolean, an object, or an array rejects the file. `environment` missing, or not an object, rejects the file.

## Names

Whitespace is not trimmed. Characters outside the set below are rejected, including letters from other writing systems.

| Item | Allowed | Length | Shape |
| --- | --- | --- | --- |
| Vault name | ASCII letters, digits, hyphens | 3 to 24 | Starts with a letter. Ends with a letter or a digit. No consecutive hyphens. |
| Secret name | ASCII letters, digits, hyphens | 1 to 127 | Consecutive hyphens and leading or trailing hyphens are allowed. |
| Environment variable name | ASCII letters, digits, underscores | 1 to 128 | Starts with a letter or an underscore. |

Two environment variable names that differ only by ASCII letter case are rejected. Two secret names that differ only by ASCII letter case are rejected. Two mappings may share a secret name when every character matches.

## What this file is not

- It does not contain secret values.
- It does not prove the vault or the secret names exist.
- It does not name a cloud, a subscription, or a second vault.
- Applications do not read it at runtime. Solo Dev Vault does.
