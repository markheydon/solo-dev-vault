# Data Model: Repository Manifest

Entities for [spec.md](spec.md). Field rules match [contracts/repository-manifest.md](contracts/repository-manifest.md). Outcomes match [contracts/library.md](contracts/library.md).

## Repository manifest

The accepted document. Immutable. Built only after every rule below has passed.

| Field | Type | Rules |
| --- | --- | --- |
| `VaultName` | string | The `vault` text, spelling unchanged. |
| `Mappings` | ordered list of environment mappings | One entry per `environment` property, in file order. At least one. |

Relationships: one manifest has one vault name and one or more mappings. A mapping references a secret name. Two mappings may reference the same secret name when the spelling is identical.

The manifest does not store a path, a subscription, a cloud, tags, profiles, or any secret value.

## Environment mapping

| Field | Type | Rules |
| --- | --- | --- |
| `EnvironmentVariableName` | string | Object key, unescaped, spelling unchanged. |
| `SecretName` | string | Object value, unescaped, spelling unchanged. The value is a secret name, not a secret value. |

## Name rules

Applied to the unescaped string. No trimming. ASCII only.

| Item | Allowed characters | Length | Shape |
| --- | --- | --- | --- |
| Vault name | `A-Z`, `a-z`, `0-9`, hyphen | 3 to 24 | Starts with a letter. Ends with a letter or a digit. No consecutive hyphens. |
| Secret name | `A-Z`, `a-z`, `0-9`, hyphen | 1 to 127 | No other characters. Consecutive hyphens are allowed. A leading or trailing hyphen is allowed. |
| Environment variable name | `A-Z`, `a-z`, `0-9`, underscore | 1 to 128 | Starts with a letter or an underscore. |

Case comparison for conflicts maps `A-Z` to `a-z` and leaves every other character unchanged. It does not use the current culture.

## Manifest outcome

One of three states. Validation does not throw.

| State | When | Payload |
| --- | --- | --- |
| Absent | `ReadAsync` found no `solo-vault.json` | No manifest and no diagnostic |
| Accepted | The file or buffer passed every rule | One repository manifest |
| Rejected | A supplied file or buffer broke a rule | One diagnostic |

Invariants:

- Absent has neither a manifest nor a diagnostic.
- Accepted has a manifest and no diagnostic.
- Rejected has a diagnostic and no manifest.

`Parse` never returns Absent.

## Manifest diagnostic

| Field | Type | Rules |
| --- | --- | --- |
| `Rule` | closed set in [contracts/diagnostics.md](contracts/diagnostics.md) | The broken rule. |
| `Location` | `File`, `Vault`, `Environment`, or `EnvironmentVariable` | Where the rule failed. |
| `Message` | string | Fixed sentence for the rule. May include legal environment variable names only where the diagnostics contract allows them. |
| `EnvironmentVariableNames` | ordered list of strings | Empty unless the rule allows names. One name when a single mapping failed. Both names, in file order, for a case conflict. Every entry has already passed the environment-variable rule. |

No field holds a rejected vault string, a rejected secret name, a rejected environment variable name, or any other file contents. `EnvironmentVariableNames` is empty in those cases.

## File identity

| Fact | Rule |
| --- | --- |
| File name | `solo-vault.json` only |
| Location | The repository root passed to `ReadAsync`. No other path is consulted. |
| Maximum size | 65,536 bytes. Larger files are rejected and are not a model. |
| Encoding | UTF-8, with an optional BOM that is not part of the JSON text. |

## State transitions

There is no stored lifecycle. Each call reads the current bytes and returns one outcome.

```text
no file at the root
        |
        v
     Absent

supplied bytes or a readable file
        |
        +-- size, encoding, JSON, or name rule fails --> Rejected
        |
        +-- all rules pass --> Accepted
```

Checking a manifest does not create, update, or delete the file. It does not contact Azure.

## Canonical accepted example

Vault name `mark-dev-secrets`. Mappings, in order:

| Environment variable | Secret name |
| --- | --- |
| `FREEAGENT_CLIENT_ID` | `freeagent-sandbox-client-id` |
| `FREEAGENT_CLIENT_SECRET` | `freeagent-sandbox-client-secret` |
