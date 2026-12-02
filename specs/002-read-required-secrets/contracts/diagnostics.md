# Contract: Read diagnostics

Messages for [library.md](library.md). A failed `ReadAsync` returns one `SecretReadFailure`. The message is chosen from this file and is not built from exception text, response bodies, or headers.

## Kinds

| Kind | When | `VaultName` | `SecretName` |
| --- | --- | --- | --- |
| `VaultName` | The vault string fails the vault name rule, or it is null. | Absent | Absent |
| `NoSecretNames` | The vault name passed, and the secret list is null or empty. | Absent | Absent |
| `SecretName` | The vault name passed, the list is not empty, and a secret name fails the secret name rule. | Absent | Absent |
| `NotSignedIn` | The names passed, and there is no usable Azure CLI sign-in. | The vault name | Absent, unless the failure happens during a named read |
| `NotAllowed` | The platform specifically indicates the identity may not read. | The vault name | The secret name |
| `NoCurrentValue` | The platform specifically indicates the secret is missing, disabled, or has no active value. | The vault name | The secret name |
| `VaultUnreachable` | The platform specifically indicates the vault cannot be reached or does not exist. | The vault name | The secret name when a read was in progress |
| `Unreadable` | The read failed and the signal is not one of the specific causes above. | The vault name | The secret name when a read was in progress |

`VaultName`, `NoSecretNames`, and `SecretName` are the only kinds that can be returned before sign-in. They are also the only kinds whose message does not include a vault name or a secret name.

## Messages

Each sentence is fixed. Substitute only a vault name or secret name that has already passed the naming rules.

| Kind | Message |
| --- | --- |
| `VaultName` | `The vault name check failed.` |
| `NoSecretNames` | `The no secret names check failed.` |
| `SecretName` | `The secret name check failed.` |
| `NotSignedIn` before a named read | `Not signed in for vault '{vault}'.` |
| `NotSignedIn` during a named read | `Not signed in for vault '{vault}' while reading '{secret}'.` |
| `NotAllowed` | `Not allowed to read '{secret}' in vault '{vault}'.` |
| `NoCurrentValue` | `No current value for '{secret}' in vault '{vault}'.` |
| `VaultUnreachable` during a named read | `Vault '{vault}' could not be reached while reading '{secret}'.` |
| `Unreadable` during a named read | `Secret '{secret}' in vault '{vault}' could not be read.` |
| `Unreadable` before a named read | `A secret in vault '{vault}' could not be read.` |

The name-check messages are the whole message. They do not gain a suffix that contains the rejected text, a list position, or a secret name.

## Platform signals

The gateway classifies the SDK signal. The reader then fills the message. Unrecognised signals use `Unreadable`.

| Signal | Kind |
| --- | --- |
| Azure CLI cannot be started, or token acquisition throws `CredentialUnavailableException` or `AuthenticationFailedException` | `NotSignedIn` |
| HTTP 401 | `NotSignedIn` |
| HTTP 404 and error code `SecretNotFound` | `NoCurrentValue` |
| Error code or inner error code `SecretDisabled` | `NoCurrentValue` |
| Error code or inner error code `AccessDenied`, `ForbiddenByRbac`, `ForbiddenByPolicy`, or `ForbiddenByFirewall` | `NotAllowed` |
| Error code or inner error code `VaultNotFound` | `VaultUnreachable` |
| `HttpRequestException` or a socket failure before an HTTP status | `VaultUnreachable` |
| HTTP 403 `Forbidden` with no recognised inner code | `Unreadable` |
| Any other HTTP status or error code, including 404 with a different code, 429, and 5xx | `Unreadable` |
| Azure CLI returns a Key Vault DNS suffix that is not on the allowlist in [research.md](../research.md) | `Unreadable` before a named read |

Inner error code is the JSON string at `error.innererror.code` when the top-level error code is `Forbidden`. No other part of the body is read into the outcome.

A soft-deleted secret is not queried through the deleted-secret API. When the service reports that name as `SecretNotFound`, the kind is `NoCurrentValue`.

## Leak rules

- Do not place a secret value in `Message`, `VaultName`, `SecretName`, an exception, a log line, or a test assertion message.
- A test that rejects an illegal name supplies a sentinel string in the bad input and asserts that the message does not contain that sentinel.
- A test that simulates a platform failure supplies the kind, or a status and error code, and asserts the fixed sentence. It does not assert SDK message text.
