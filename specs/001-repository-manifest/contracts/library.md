# Contract: Manifest library

In-process API for [repository-manifest.md](repository-manifest.md). There is no CLI and no HTTP surface in this slice.

Namespace: `SoloDevVault.Manifest`. Assembly: `SoloDevVault`.

## Types

Accepted data:

- `RepositoryManifest` with `VaultName` and an ordered `Mappings` list.
- `EnvironmentMapping` with `EnvironmentVariableName` and `SecretName`.

Result:

- `ManifestOutcome` with a kind `Absent`, `Accepted`, or `Rejected`.
- Accepted carries a `RepositoryManifest`. Rejected carries a `ManifestDiagnostic`. Absent carries neither.
- `ManifestDiagnostic` fields are `Rule`, `Location`, `Message`, and `EnvironmentVariableNames`, as in [diagnostics.md](diagnostics.md).

`Rule` and `Location` are closed enumerations. Their names match the diagnostics contract.

## Operations

```text
ReadAsync(repositoryRoot, cancellationToken) -> Task<ManifestOutcome>
Parse(utf8Bytes) -> ManifestOutcome
```

`FileName` is the constant `solo-vault.json`. `MaxFileBytes` is the constant `65536`.

### `ReadAsync`

- Combines `repositoryRoot` with `solo-vault.json` and reads no other path.
- Missing file or missing directory: `Absent`.
- Existing file that cannot be opened or read: `Rejected` with `Unreadable`.
- Existing file: apply the same checks as `Parse` to the bytes actually read. If the length is known to exceed `MaxFileBytes` before the read, return `TooLarge` without loading the body into the diagnostic.
- Cancellation throws `OperationCanceledException` and does not return an outcome.
- Does not create a file, write a file, start a process, or call Azure.

### `Parse`

- Input is a buffer the caller already has. It does not return `Absent`.
- Zero-length buffer: `Empty`.
- Length greater than `MaxFileBytes`: `TooLarge`.
- Otherwise: BOM, UTF-8, JSON, and name rules from the diagnostics contract.
- Does not take a path and does not perform I/O.

Both operations are safe to call without Azure credentials. They do not read environment variables and they do not change the process environment.

## Accepted canonical result

`Parse` of the canonical object in [repository-manifest.md](repository-manifest.md) returns `Accepted` with:

- `VaultName` = `mark-dev-secrets`
- mapping 1: `FREEAGENT_CLIENT_ID` -> `freeagent-sandbox-client-id`
- mapping 2: `FREEAGENT_CLIENT_SECRET` -> `freeagent-sandbox-client-secret`

## Errors the API does not use for rule failures

Rule failures are outcomes, not thrown exceptions. The implementation must not throw `JsonException`, `FormatException`, or `InvalidOperationException` to the caller for a bad manifest. Those may occur inside the reader and must be caught and replaced with `NotJsonObject` or a more specific rule when the reader has already classified the failure without copying the exception message.
