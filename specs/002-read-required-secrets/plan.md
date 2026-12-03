# Implementation Plan: Read Required Secrets

**Branch**: `002-read-required-secrets` | **Date**: 2026-12-02 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/002-read-required-secrets/spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

Slice R2 reads the current value of each secret the caller names in one vault. It uses the developer's existing `az login` identity, returns those values in request order, and returns nothing when any name fails. It does not open `solo-vault.json`, start a process, or show a secret value in a message.

Implement that contract in the existing `SoloDevVault` class library. Check the vault name and secret names with the manifest name rules before any sign-in or network call. Then take a token with `AzureCliCredential` and call `SecretClient.GetSecretAsync` with no version. Map platform failures to the fixed sentences in the diagnostics contract, and never copy SDK exception text. Unit tests substitute the Azure boundary so the default suite stays offline.

## Technical Context

**Language/Version**: C# on .NET 10 (`net10.0`, SDK band in `global.json`)

**Primary Dependencies**: `Azure.Identity` 1.21.0 (`AzureCliCredential`; the package type-forwards into `Azure.Core` 1.53.0) and `Azure.Security.KeyVault.Secrets` 4.12.0 (`SecretClient`). Re-check both for the latest stable version when they are added to `Directory.Packages.props`. No other new package.

**Storage**: N/A in the repository. Secret values stay in Azure Key Vault and in the in-memory success result for the caller of this slice.

**Testing**: xUnit v3 with Microsoft.Testing.Platform, built-in `Assert`, and NSubstitute at the internal gateway. The default suite does not use Azure. A live read is optional and stays out of CI.

**Target Platform**: `net10.0` class library used later by the `sv` CLI on Windows and Linux. This slice does not add a CLI.

**Project Type**: Library inside the current single production project.

**Performance Goals**: A two-secret read completes in under 30 seconds when the vault answers promptly (SC-001). Reads are sequential. A repeated name is one GET.

**Constraints**: No secret value in the parent shell, files, logs, telemetry, exception text, or diagnostics. Name failures happen before sign-in and do not echo the rejected text. No hosted identity and no Solo Dev Vault client secret. UK English. No em dash. Warnings are errors. Public members need XML documentation.

**Scale/Scope**: One vault and the names in a single request. Typical requests are the two or three secrets in a manifest. Listing, writing, versions, certificates, keys, and `sv run` are out of this slice.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

### Pre-research

| Gate | Result | Evidence |
| --- | --- | --- |
| I. Secrets safety | Pass | FR-008 and FR-009 forbid values in messages, files, logs, telemetry, and exceptions. Success hands values only to the in-memory caller. This slice does not display them. |
| II. Azure Key Vault and Entra | Pass | The read uses the developer identity from `az login` and existing RBAC. No bootstrap client secret. Hosted identity is excluded. |
| III. Tests without live Azure | Pass | Name checks are pure. The Azure call sits behind a substitute. Live reads are optional and do not block CI. |
| IV. Scope and architecture | Pass | Work stays on roadmap R2. One existing project. The new public reader types, and the two Azure packages, are recorded in an ADR with the implementing change. |
| V. Engineering quality gates | Pass | `net10.0`, warnings as errors, XML docs, UK English, and the existing format, build, and test gates. |

### Post-design

Re-checked after `research.md`, `data-model.md`, `contracts/`, and `quickstart.md`. The design still uses one project, result values instead of exception text, `AzureCliCredential` rather than `DefaultAzureCredential`, and offline unit tests. `CurrentSecretValue` does not print its value. No gate failed. No entry in Complexity Tracking.

The two Azure packages are the dependency `docs/explanation/tech-stack.md` and roadmap R2 already expect. Implementation pins them in `Directory.Packages.props` and adds no further package.

## Project Structure

### Documentation (this feature)

```text
specs/002-read-required-secrets/
├── plan.md              # This file
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/           # Phase 1
│   ├── library.md
│   └── diagnostics.md
├── checklists/
│   └── requirements.md
└── tasks.md             # Phase 2 (/speckit-tasks)
```

### Source Code (repository root)

```text
src/SoloDevVault/
├── Manifest/            # existing R1 reader; name validator reused
└── Secrets/
    ├── RequiredSecretReader.cs
    ├── SecretReadOutcome.cs
    ├── CurrentSecretValue.cs
    ├── SecretReadFailure.cs
    ├── SecretReadFailureKind.cs
    ├── SecretReadMessages.cs          (internal)
    ├── IRequiredSecretGateway.cs      (internal)
    ├── AzureCliSecretGateway.cs       (internal)
    └── SecretFailureClassifier.cs     (internal)

tests/SoloDevVault.Tests/
└── Secrets/
    ├── RequiredSecretReaderTests.cs
    └── SecretFailureClassifierTests.cs

adr/adr-0002-read-required-secrets.md
```

**Structure Decision**: Keep `src/SoloDevVault` and `tests/SoloDevVault.Tests`. Add a `Secrets` folder beside `Manifest`. Reuse `ManifestNameValidator` rather than copying the name rules. The public surface is the reader and the outcome types. The gateway that calls `AzureCliCredential` and `SecretClient` is internal, and tests receive `InternalsVisibleTo` so they can substitute it. Do not add a CLI project or a second production project. With the implementing change, add `adr/adr-0002-read-required-secrets.md` (Accepted) for this reader, the Azure CLI credential, and the two packages, and update the ADR index. Update the open credential bullet in `docs/explanation/tech-stack.md` so it records that R2 uses `AzureCliCredential`.

## Complexity Tracking

No constitution violations require justification.

## Implementation notes for `/speckit-tasks`

- Public behaviour is fixed by [contracts/library.md](contracts/library.md) and [contracts/diagnostics.md](contracts/diagnostics.md). Do not add a second error vocabulary.
- Name failures and vault failures return `SecretReadOutcome` failed. They do not throw. `OperationCanceledException` from the caller's token still propagates.
- SDK and CLI exceptions are caught inside the gateway. Their `Message` is never copied into a failure, a log, or a rethrown exception.
- Call `GetSecretAsync` only, with a null version. Do not call list, deleted-secret, set, or update methods.
- `CurrentSecretValue` must not reveal `Value` from `ToString` or a debugger display.
- Tests live in `tests/SoloDevVault.Tests`, follow `Method_State_Expected`, and use NSubstitute for the gateway. Assert order, the failure kind, the fixed message, and that a sentinel in rejected input is absent.
- Adding `Azure.Identity` and `Azure.Security.KeyVault.Secrets` is part of implementing this plan. Pin the latest stable versions in `Directory.Packages.props` at that time. Do not add any other package.
- Out of scope: parsing `solo-vault.json` again, `sv` commands, child processes, managed identity, and writing secrets anywhere.
