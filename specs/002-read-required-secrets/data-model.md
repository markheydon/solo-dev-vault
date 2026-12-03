# Data Model: Read Required Secrets

Entities for [spec.md](spec.md). The public shape is [contracts/library.md](contracts/library.md). Messages and platform mapping are [contracts/diagnostics.md](contracts/diagnostics.md).

This slice does not open `solo-vault.json` and does not persist a secret. The only store is Azure Key Vault, and this model does not copy the vault.

## Read request

Input to one call. It is not stored.

| Field | Type | Rules |
| --- | --- | --- |
| `VaultName` | string | One short vault name. Null, empty, or any string that fails the vault name rule is a vault name failure. |
| `SecretNames` | ordered list of strings | At least one entry after the vault name has passed. Null or empty is "no secret names". Each entry is checked in order. The first illegal entry fails the whole request as "secret name". |

The request contains no secret values, no version, no certificate, and no key.

Validation order, with no sign-in and no network:

1. Vault name.
2. No secret names.
3. Secret name.

The first failing check is the only one reported.

## Current secret value

Present only on a successful read. One entry per requested name, in request order.

| Field | Type | Rules |
| --- | --- | --- |
| `Name` | string | The spelling the caller supplied for that position. |
| `Value` | string | The current vault text, including empty text and text that contains more than one line. No trim and no rewrite. |

A repeated name produces one vault read. Each position still has its own entry, and each entry carries that same current text.

`ToString` on this type returns a fixed label. It does not include `Name` or `Value`.

## Read outcome

| Kind | Payload |
| --- | --- |
| Succeeded | The ordered current values. No failure. |
| Failed | No values. One read failure. |

There is no partial success. If the second name fails, the value already read for the first name is discarded and is not returned.

## Read failure

| Field | Type | Rules |
| --- | --- | --- |
| `Kind` | closed enumeration | One of the kinds in [contracts/diagnostics.md](contracts/diagnostics.md). |
| `Message` | string | The fixed sentence for that kind. It does not include platform text. |
| `VaultName` | string or absent | Set only after the vault name check has passed. |
| `SecretName` | string or absent | Set only when a secret name that passed the naming rules is the one that failed. Absent for a name-check failure and for not signed in before any secret read. |

Name-check failures leave both name fields absent, including when the caller passed text that is not a legal name.

## Name rules

The same rules as the repository manifest. The implementation calls the existing manifest name validator. No trimming. ASCII only.

| Item | Allowed | Length | Shape |
| --- | --- | --- | --- |
| Vault name | ASCII letters `A-Z` and `a-z`, digits `0-9`, hyphens | 3 to 24 | Starts with a letter. Ends with a letter or a digit. No consecutive hyphens. |
| Secret name | ASCII letters `A-Z` and `a-z`, digits `0-9`, hyphens | 1 to 127 | No other characters. Consecutive hyphens and leading or trailing hyphens are allowed. |

Letter case is significant in the result spelling. The vault's own lookup decides which stored secret matches. Diagnostics use the requested spelling.

## State transitions

```text
request
  -> name check failed        (no sign-in, no vault)
  -> not signed in            (names accepted, no token, no secret GET)
  -> suffix not allowlisted   (names accepted, CLI ran, no secret GET)
  -> read names in order
       -> current value       (continue)
       -> read failure        (stop, return no values)
  -> succeeded                (one value per requested name)
```

A sign-in that appears after a not-signed-in outcome does not change that outcome. The next call may succeed.

## What this model does not contain

- A manifest path, environment variable name, or child process.
- A secret version, a deleted-secret record, a certificate, or a key.
- A Solo Dev Vault client id, client secret, or cloud setting.
- Any file, environment variable, or log field that holds `Value`.
