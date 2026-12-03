# Contract: Required secret reader

In-process API for [data-model.md](../data-model.md). There is no CLI and no HTTP surface in this slice. The product does not expose Key Vault to the caller.

Namespace: `SoloDevVault.Secrets`. Assembly: `SoloDevVault`.

## Types

Request fields are the arguments of `ReadAsync`, not a separate document type.

Result:

- `SecretReadOutcome` with kind `Succeeded` or `Failed`.
- Succeeded carries an ordered list of `CurrentSecretValue`. Failed carries a `SecretReadFailure` and no values.
- `CurrentSecretValue` has `Name` and `Value`. Its string form is the fixed label `CurrentSecretValue` and does not include either field.
- `SecretReadFailure` has `Kind`, `Message`, and optional `VaultName` and `SecretName`, as in [diagnostics.md](diagnostics.md).

`Kind` on the failure is a closed enumeration. Names match the diagnostics contract.

## Operation

```text
ReadAsync(vaultName, secretNames, cancellationToken) -> Task<SecretReadOutcome>
```

`secretNames` is an ordered list. The reader does not accept a path, a manifest, a version, or a credential string.

### Order of work

1. Apply the name rules. On failure, return `Failed` and do not call the gateway.
2. Ask the gateway to prepare the developer sign-in for that vault name. On failure, return `Failed` and do not read a secret.
3. Read the current value of each distinct secret name in first-seen order. Place that value in every requested position that used the name.
4. On the first read failure, stop. Return `Failed` and no values, including values already retrieved for earlier names.
5. When every name has a value, return `Succeeded` with one entry per requested name, in request order.

### Cancellation

If `cancellationToken` is cancelled, `ReadAsync` throws `OperationCanceledException`. It does not return an outcome and it does not include a secret value in the exception.

### What the operation does not do

- Open `solo-vault.json` or any other file.
- List secrets, list versions, read a deleted secret, set a secret, or change access.
- Start a child process, change the parent environment, or write a secret value to a file, log, or telemetry field.
- Prompt for interactive login.
- Use a hosted application identity or a client secret.

## Composition

`RequiredSecretReader` has a public constructor with no arguments. That constructor uses the Azure CLI credential and `SecretClient.GetSecretAsync` described in [research.md](../research.md).

An internal constructor accepts the gateway used by tests. The test assembly is named in `InternalsVisibleTo`. Production callers use the public constructor only.

The gateway is not a public type. It can prepare a sign-in and read one current value. It cannot list or write.

## Errors the API does not use for a failed read

Name failures and vault failures are outcomes, not thrown exceptions. The implementation must not throw `RequestFailedException`, `CredentialUnavailableException`, `AuthenticationFailedException`, or `HttpRequestException` to the caller. Those may occur inside the gateway and must be replaced with a `SecretReadFailure` whose message is one of the fixed sentences.
