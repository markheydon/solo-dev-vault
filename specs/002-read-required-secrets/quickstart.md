# Quickstart: Read Required Secrets

Validation for the reader in [contracts/library.md](contracts/library.md). The default commands do not sign in to Azure and do not contact a vault.

## Prerequisites

- .NET 10 SDK, as pinned in `global.json`.
- Repository root as the working directory.
- No `az login` and no Key Vault for the default suite.

## Default checks

Run the suite:

```bash
dotnet test SoloDevVault.slnx -c Release
```

The secret-reader tests must pass with no network. They construct `RequiredSecretReader` with a substitute gateway and cover:

1. Two legal names return two current values, in request order, and the gateway is asked only for those names.
2. The same secret name twice returns that value twice and the gateway is asked once.
3. An empty value and a value that contains more than one line come back unchanged.
4. An illegal vault name, an empty secret list, and an illegal secret name each fail with the matching sentence in [contracts/diagnostics.md](contracts/diagnostics.md). The gateway is not called. The message does not contain a sentinel that was placed in the rejected text. When the vault name and a secret name are both illegal, the vault name sentence is the one returned. When the developer would also not be signed in, the name check still wins.
5. A legal request whose gateway reports not signed in returns no values and the not-signed-in sentence, including the vault name.
6. The first secret can be read and a later secret cannot. The outcome has no values, and the message names the vault and the failing secret.
7. A platform signal of `SecretNotFound` or `SecretDisabled` uses the no-current-value sentence. A plain HTTP 403 with no recognised inner code uses the could-not-be-read sentence and does not say "not allowed" or "no current value". `VaultNotFound` and a transport failure use the could-not-be-reached sentence. `AccessDenied` uses the not-allowed sentence.
8. `ToString` on a current value does not contain the value text.

## Optional live check

This check is not part of `dotnet test` and is not required for a contributor who has no vault.

1. `az login` as a user who can already read two secrets in one vault.
2. Call the public `RequiredSecretReader` with that vault's short name and those two secret names.
3. Confirm both current values match what the portal shows, in the requested order.
4. Confirm the process wrote no file that contains those values, and that a deliberate bad secret name prints `The secret name check failed.` with the bad text absent from the output.

Do not print the values in a commit, a log pasted into an issue, or a test name.

## SC-001 timing (optional)

Spec **SC-001** expects a two-secret read to finish within 30 seconds when the vault answers promptly. That timing is verified only in the optional live check above. The default `dotnet test` suite does not measure latency.
