---
title: "ADR-0002: Read required secrets (R2)"
status: "Accepted"
date: "2026-12-02"
authors: "Solo Dev Vault maintainers"
tags: ["architecture", "secrets", "azure", "r2"]
---

# ADR-0002: Read required secrets (R2)

**Status:** Accepted

## Context

Slice R2 must read the current value of each secret the caller names in one vault, using the developer's existing `az login` identity. Success hands values only to the in-memory caller. Every failure returns no values and uses fixed UK English diagnostics without platform exception text or rejected name text. The default test suite must run offline with a substituted Azure boundary.

## Decision

- Implement the reader in the existing `SoloDevVault` project under public namespace `SoloDevVault.Secrets`.
- Expose `RequiredSecretReader.ReadAsync` returning `SecretReadOutcome` (`Succeeded` with `CurrentSecretValue` entries or `Failed` with `SecretReadFailure`). Do not throw for name or vault failures.
- Reuse internal `ManifestNameValidator` for vault and secret name checks before any sign-in or network call.
- Use `Azure.Identity.AzureCliCredential` only. Do not use `DefaultAzureCredential`, managed identity, or client-secret credentials.
- Call `SecretClient.GetSecretAsync` with a null version only. Pin `Azure.Identity` 1.21.0 and `Azure.Security.KeyVault.Secrets` 4.12.0 in central package management.
- Hide the Azure boundary behind internal `IRequiredSecretGateway`. Grant `InternalsVisibleTo` for `SoloDevVault.Tests` and `DynamicProxyGenAssembly2` so NSubstitute can substitute the gateway.
- Classify platform signals with fixed kinds and messages defined in the feature diagnostics contract.

## Consequences

### Positive

- **POS-001**: Unit tests cover success, failure, and safety rules without `az login` or Key Vault.
- **POS-002**: A single assembly keeps R2 scope aligned with constitution proportionality.
- **POS-003**: Result types avoid leaking SDK messages or secret values into exceptions.

### Negative

- **NEG-001**: Sign-in limited to Azure CLI in this slice; other developer tools fail as not signed in until a later slice.
- **NEG-002**: Two Azure packages increase restore size and require ongoing version maintenance in `Directory.Packages.props`.

## Alternatives Considered

### `DefaultAzureCredential`

- **ALT-001**: **Description**: Use the standard chained credential for local and hosted environments.
- **ALT-002**: **Rejection Reason**: The chain tries managed identity and environment credentials before CLI, violating FR-006.

### Shell `az keyvault secret show`

- **ALT-003**: **Description**: Invoke the Azure CLI to print secret JSON.
- **ALT-004**: **Rejection Reason**: CLI stdout is a leak path for secret values.

### Separate `SoloDevVault.Azure` project

- **ALT-005**: **Description**: Isolate Azure SDK types in another assembly.
- **ALT-006**: **Rejection Reason**: No second host exists yet; one project matches plan and ADR-0001 precedent.

## Implementation Notes

- **IMP-001**: Production types live under `src/SoloDevVault/Secrets/`; tests under `tests/SoloDevVault.Tests/Secrets/`.
- **IMP-002**: `CurrentSecretValue.ToString()` returns the fixed label `CurrentSecretValue` only.
- **IMP-003**: Merge gates are Release build with warnings as errors and full `dotnet test`.

## References

- **REF-001**: [specs/002-read-required-secrets/spec.md](../specs/002-read-required-secrets/spec.md)
- **REF-002**: [specs/002-read-required-secrets/contracts/](../specs/002-read-required-secrets/contracts/)