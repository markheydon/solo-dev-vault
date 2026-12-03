# Research: Read Required Secrets

Phase 0 for [spec.md](spec.md). Every technical choice below is resolved. There is no remaining NEEDS CLARIFICATION item.

Evidence used on 2026-12-02: `dotnet-inspect` on `Azure.Identity` 1.21.0 and `Azure.Security.KeyVault.Secrets` 4.12.0, the Microsoft Learn pages for `DefaultAzureCredential`, Key Vault REST error codes, and Key Vault endpoint suffixes, and the Azure CLI cloud suffix `keyvault_dns`.

## Credential

**Decision:** Use `Azure.Identity.AzureCliCredential` (package `Azure.Identity` 1.21.0, which type-forwards the credential types into `Azure.Core` 1.53.0). Do not use `DefaultAzureCredential`. Do not construct `EnvironmentCredential`, `ManagedIdentityCredential`, `WorkloadIdentityCredential`, `ClientSecretCredential`, or `InteractiveBrowserCredential`.

**Rationale:** Constitution II and FR-004 require the developer's Microsoft Entra sign-in and forbid a Solo Dev Vault client secret. FR-006 says a hosted application identity must not satisfy the read, and a missing local sign-in must fail as not signed in. `DefaultAzureCredential` tries `EnvironmentCredential`, `WorkloadIdentityCredential`, and `ManagedIdentityCredential` before `AzureCliCredential` ([DefaultAzureCredential](https://learn.microsoft.com/en-us/dotnet/api/azure.identity.defaultazurecredential)). That order would read secrets with a hosted identity or with `AZURE_CLIENT_SECRET` when `az login` is absent. `AzureCliCredential` uses only the identity from `az login`, which is the sign-in named in `GOALS.md`, the Dev Container, and roadmap R2. The SDK starts the Azure CLI to obtain a token. This slice does not parse `az` output for the secret value.

A failed token request surfaces as `CredentialUnavailableException` or `AuthenticationFailedException`. Both mean not signed in. Their `Message` text is discarded.

`InteractiveBrowserCredential` is excluded so a failed request does not open a browser. The spec says a request that has already failed for lack of sign-in stays failed.

**Alternatives considered:**

- `DefaultAzureCredential` with every non-CLI source excluded. Rejected. A later SDK change could add another non-interactive source, and the type exists to mix hosted and local identities.
- `ChainedTokenCredential` of Azure CLI, Azure Developer CLI, Azure PowerShell, and Visual Studio. Rejected for this slice. Those tools can be signed in to different clouds, and the vault host has to match one cloud. The documented MVP sign-in is `az login`.
- Shelling out to `az keyvault secret show`. Rejected. The CLI prints the secret value on standard output, which is the leak path this slice exists to avoid. Roadmap R2 asks for the SDK rather than an `az` read.

Developer sign-in that exists only in Visual Studio, Azure PowerShell, or the Azure Developer CLI is reported as not signed in until a later slice adds it without breaking FR-006.

## Vault host

**Decision:** After the name checks pass, resolve the Key Vault DNS suffix from the active Azure CLI cloud (`suffixes.keyVaultDns`, for example `.vault.azure.net`). Accept only these exact strings:

| Suffix | Cloud |
| --- | --- |
| `.vault.azure.net` | Azure public |
| `.vault.usgovcloudapi.net` | Azure Government |
| `.vault.azure.cn` | Azure China |
| `.vault.microsoftazure.de` | Azure Germany (legacy) |

The vault URI is `https://{vaultName}{suffix}/`. The token scope is `https://{suffix without the leading dot}/.default`. Request that token before any secret GET, so a missing sign-in does not depend on the vault answering.

If the Azure CLI cannot be started, or the suffix is missing or not in the table, fail as not signed in when the CLI itself did not run, and as "secret could not be read" when the CLI ran but the suffix is not in the table. Do not copy CLI stderr or the rejected suffix into the message.

**Rationale:** The spec says the vault is the short name, and the cloud is the one the developer is already using. It also says sovereign-cloud selection is not a separate Solo Dev Vault setting. The Azure CLI cloud list is that existing choice. `AzureCliCredential` does not expose the suffix, so a separate `az cloud show` is required. The allowlist stops a surprising CLI string from becoming a host name.

**Alternatives considered:**

- Always use `https://{vaultName}.vault.azure.net/`. Rejected. A developer already using Azure Government or Azure China would be sent to the public cloud.
- A Solo Dev Vault configuration key for the cloud. Rejected. The spec forbids a separate setting.

## Secret read

**Decision:** Call `SecretClient.GetSecretAsync(name, version: null, cancellationToken)` and no other `SecretClient` method. Package `Azure.Security.KeyVault.Secrets` 4.12.0. On that version the method is `GetSecretAsync(string name, string version, SecretContentType? outContentType, CancellationToken cancellationToken)`. Pass `version` null and leave `outContentType` unset so the service returns the current secret value unchanged. Read the `Value` string only. Keep the secret name spelling the caller supplied. If `Value` is null on a successful response, deliver an empty string.

Repeat names in one request produce one GET. The same string is then placed in each requested position. A failure for that name fails the whole request.

Create the credential and the client for that request only. Do not cache a failed sign-in. Dispose the client when the request finishes. Do not enable Azure content logging, and do not attach a listener that writes request or response bodies.

**Rationale:** FR-003 is the current value only: no version, no list, no write, no deleted-secret read, no certificate conversion. `GetSecret` is the data-plane get. `GetPropertiesOfSecrets`, `GetDeletedSecret`, `SetSecret`, and the other methods on the same type are out of scope and must not be called. A null version is how this client asks for the current version. Collapsing duplicate names matches the spec rule that the vault is not asked for any other name and that one current value fills every repeated entry.

**Alternatives considered:**

- `GetSecretAsync` with a version taken from a previous list call. Rejected. Listing versions is out of scope, and an older version must not replace a missing current value.
- `Azure.ResourceManager` to discover the vault resource id. Rejected. The spec identifies the vault by short name, and a control-plane list is a different permission.

## Failure classification

**Decision:** Map platform signals to the fixed causes in [contracts/diagnostics.md](contracts/diagnostics.md). Use `RequestFailedException.Status`, `RequestFailedException.ErrorCode`, and, only when `ErrorCode` is `Forbidden`, the JSON `error.innererror.code` from `GetRawResponse()`. Never copy `Exception.Message`, the response body, or a header into the outcome.

| Signal | Cause |
| --- | --- |
| `CredentialUnavailableException`, `AuthenticationFailedException`, or HTTP 401 | Not signed in |
| HTTP 404 and `ErrorCode` `SecretNotFound` | No current value |
| `SecretDisabled` as `ErrorCode` or as `innererror.code` | No current value |
| `AccessDenied`, `ForbiddenByRbac`, `ForbiddenByPolicy`, or `ForbiddenByFirewall` | Not allowed |
| `VaultNotFound`, or a transport failure (`HttpRequestException`, socket failure) before an HTTP status | Vault could not be reached |
| Any other status or code, including HTTP 403 `Forbidden` with no recognised inner code | Secret could not be read |

User cancellation (`OperationCanceledException` while the caller's `CancellationToken` is cancelled) propagates. It is not an outcome.

**Rationale:** `RequestFailedException` exposes `Status` and `ErrorCode` only. The disabled-secret body is HTTP 403 `Forbidden` with `innererror.code` `SecretDisabled`, so the top-level code alone cannot separate "disabled" from "not allowed". A plain 403 is also what several vault-missing and firewall cases share, which is why the spec requires "secret could not be read" when those causes look the same. `SecretNotFound` is the specific missing-secret signal from the Key Vault secret client troubleshooting notes. Soft-deleted secrets are not read back with `GetDeletedSecret`; a get of a name that has no active version is `SecretNotFound`, which is "no current value". `VaultNotFound` is the service code the Azure CLI surfaces when the vault host says the vault was not found. A connection or DNS failure has no HTTP status and is the specific "could not be reached" case.

**Alternatives considered:**

- Treat every HTTP 403 as not allowed. Rejected. The clarifications say a 403 that does not distinguish permission, a missing vault, and a disabled secret must not claim "not allowed" or "no current value".
- Treat every HTTP 404 as no current value. Rejected. `VaultNotFound` is a different code and is the specific vault signal.
- Search `Exception.Message` for phrases such as "does not have secrets get permission". Rejected. Those sentences can contain the vault name and other request details, and they are the raw platform text FR-009 forbids.

## Library shape

**Decision:** Add the public types under `SoloDevVault.Secrets` in the existing `src/SoloDevVault` project. `RequiredSecretReader.ReadAsync` returns a `SecretReadOutcome` and does not throw for a rejected name or a failed read. Name checks call the existing internal `ManifestNameValidator`. An internal gateway interface is the Azure boundary. The test project receives `InternalsVisibleTo` so tests can pass an NSubstitute gateway. `CurrentSecretValue.ToString` returns a fixed label and does not include the value.

**Rationale:** R1 already established one library and result types instead of thrown framework exceptions. The manifest validator is the naming rule this spec says to reuse. `SecretClient` methods are a large surface, so the reader depends on a one-method gateway rather than on the SDK type. The default test suite can then run with no Azure token and no network, which constitution III requires. A record that includes `Value` would print the secret from the generated `ToString`.

**Alternatives considered:**

- A new `SoloDevVault.Azure` project. Rejected. One production project still holds the feature, and a split can wait until the CLI host exists.
- A public Azure-facing interface. Rejected. Callers need the outcome, not the SDK. The gateway stays internal.
- Static `ReadAsync` with no seam. Rejected. The Azure call is a boundary the constitution says to substitute in unit tests.

## Packages

**Decision:** Implementation adds exactly two direct packages, pinned in `Directory.Packages.props` at the latest stable versions available when they are added. On 2026-12-02 those versions are `Azure.Identity` 1.21.0 and `Azure.Security.KeyVault.Secrets` 4.12.0. Re-check before the edit. Add no other package.

**Rationale:** The repository has no Azure SDK today. Roadmap R2 and `docs/explanation/tech-stack.md` already name these libraries. Central package management is already in place. Versions drift, so the pin is confirmed at implementation time rather than treated as permanent in this note.

**Alternatives considered:**

- Stay on the shared framework and parse HTTP by hand. Rejected. Token acquisition, challenge handling, and error bodies are the SDK's job, and a hand-written client would be a second place that could log a secret.
