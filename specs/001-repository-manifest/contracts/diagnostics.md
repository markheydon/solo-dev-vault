# Contract: Manifest diagnostics

Rejections for [repository-manifest.md](repository-manifest.md). A diagnostic has a rule, a location, a message, and the environment variable names the rule is allowed to cite. It is the only user-facing text the check produces.

## Leakage

- The message is a fixed sentence for the rule, plus an environment variable name only in the rows that allow it.
- `EnvironmentVariableNames` lists only names that have passed the environment-variable rule. It is empty when the rule does not allow a name.
- The diagnostic does not include the rejected vault text, a rejected secret name, a rejected environment variable name, any other property name, or any other file bytes.
- Framework and I/O exception messages are not part of the diagnostic.
- Absence of `solo-vault.json` is not a diagnostic. See [library.md](library.md).

## Locations

| Location | Use |
| --- | --- |
| `File` | The file as a whole: I/O, size, encoding, JSON syntax, duplicate keys, unexpected properties. |
| `Vault` | The `vault` property is missing, not text, or not a vault name. |
| `Environment` | The `environment` object is missing, not an object, empty, or its key is not an environment variable name. Also used for case conflicts reported against the map. |
| `EnvironmentVariable` | A legal environment variable name whose value failed, or a case conflict that names those variables. |

## Rules

Checks run from top to bottom. The first failure is the result.

| Rule | When | Location | Message may name |
| --- | --- | --- | --- |
| `Unreadable` | The path exists but cannot be read. | `File` | Nothing from the file. |
| `Empty` | The file has no bytes, or only a BOM. | `File` | Nothing. |
| `TooLarge` | The file is larger than 65,536 bytes. | `File` | Nothing. |
| `NotUtf8` | The bytes after an optional BOM are not UTF-8. | `File` | Nothing. |
| `NotJsonObject` | The text is not one JSON object, including an array, comments, trailing commas, a depth the reader refuses, or truncated JSON. | `File` | Nothing. |
| `DuplicateKey` | Any JSON object repeats a key. Comparison is ordinal. | `File` | Nothing. Do not include the key. |
| `UnexpectedProperty` | The root has a property other than `vault` or `environment`. | `File` | Nothing. Do not include the property name. |
| `VaultMissing` | `vault` is absent. | `Vault` | Nothing. |
| `VaultNotText` | `vault` is not a JSON string. | `Vault` | Nothing. |
| `VaultName` | The vault string fails the vault name rule. | `Vault` | Nothing. |
| `EnvironmentMissing` | `environment` is absent. | `Environment` | Nothing. |
| `EnvironmentNotObject` | `environment` is not a JSON object. | `Environment` | Nothing. |
| `EnvironmentEmpty` | `environment` has no properties. | `Environment` | Nothing. |
| `EnvironmentName` | A key fails the environment variable rule. | `Environment` | Nothing. Do not include the key. |
| `EnvironmentValueNotText` | A value is not a JSON string. | `EnvironmentVariable` when the key is a legal environment variable name; otherwise this rule is not reached because `EnvironmentName` already failed. | That one environment variable name. |
| `SecretName` | A string value fails the secret name rule, including length over 127. | `EnvironmentVariable` | That one environment variable name. Not the secret text. |
| `EnvironmentCaseConflict` | Two legal environment variable names differ only by ASCII letter case. | `EnvironmentVariable` | Both environment variable names, in file order. |
| `SecretCaseConflict` | Two secret names differ only by ASCII letter case, and their environment variable names are legal. | `EnvironmentVariable` | Both environment variable names, in file order. Not either secret name. |

Mapping properties are read in file order. The first illegal key or value wins. Case conflicts are checked only after every mapping has passed the name rules. The first conflicting pair in file order wins.

## Message shape

Sentences are UK English and do not use an em dash. They name the rule in words a developer can fix:

- Unreadable: the manifest could not be read.
- Empty: the manifest is empty.
- Too large: the manifest is larger than 64 KB.
- Not UTF-8: the manifest is not UTF-8.
- Not a JSON object: the manifest is not a single JSON object.
- Duplicate key: the manifest repeats a JSON key.
- Unexpected property: the manifest has a property other than `vault` and `environment`.
- Vault missing or not text: `vault` must be a text vault name.
- Vault name: `vault` must be 3 to 24 ASCII letters, digits, and hyphens, start with a letter, end with a letter or digit, and contain no consecutive hyphens.
- Environment missing or not an object: `environment` must be a JSON object.
- Environment empty: `environment` must contain at least one mapping.
- Environment name: an environment variable name must be 1 to 128 ASCII letters, digits, and underscores, and must start with a letter or underscore.
- Value not text, or secret name: the named environment variable must map to a secret name of 1 to 127 ASCII letters, digits, and hyphens.
- Environment case conflict: the named environment variables differ only by letter case.
- Secret case conflict: the named environment variables map to secret names that differ only by letter case.

When a row allows names, put them in `EnvironmentVariableNames` and in the message. A single-mapping failure has one name. A case conflict has both names, in file order. Do not add any other input field.
