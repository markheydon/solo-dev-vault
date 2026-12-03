---
description: "Task list for Read Required Secrets (slice R2)"
---

# Tasks: Read Required Secrets

**Input**: Design documents from `/specs/002-read-required-secrets/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: Included per spec user scenarios, plan implementation notes, and quickstart.md. NSubstitute substitutes `IRequiredSecretGateway`; the default suite stays offline.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions

- Production: `src/SoloDevVault/Secrets/`
- Tests: `tests/SoloDevVault.Tests/Secrets/`
- Docs: `docs/explanation/`, `adr/`

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Secrets module layout, Azure package pins, and test access to internal gateway seam.

- [X] T001 Create `src/SoloDevVault/Secrets/` folder per plan.md project structure
- [X] T002 [P] Pin latest stable `Azure.Identity` and `Azure.Security.KeyVault.Secrets` in `Directory.Packages.props` per plan.md and research.md (re-check versions at implementation time)
- [X] T003 Add `PackageReference` entries for those two packages in `src/SoloDevVault/SoloDevVault.csproj`
- [X] T004 [P] Add `InternalsVisibleTo` for `SoloDevVault.Tests` in `src/SoloDevVault/SoloDevVault.csproj` per contracts/library.md

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Public outcome types, fixed diagnostics, failure classifier, gateway contract, and name-only reader path. No secret values are read until User Story 1.

**Critical**: No user story phase work should merge without `RequiredSecretReader.ReadAsync` returning name-check failures here.

- [X] T005 [P] Add `SecretReadFailureKind` closed enum matching contracts/diagnostics.md kinds in `src/SoloDevVault/Secrets/SecretReadFailureKind.cs` (XML documentation on public API per constitution V)
- [X] T006 [P] Add `CurrentSecretValue` record with `Name` and `Value` per data-model.md `CurrentSecretValue.Name` and `CurrentSecretValue.Value` in `src/SoloDevVault/Secrets/CurrentSecretValue.cs` (XML documentation on public API per constitution V)
- [X] T007 [P] Add `SecretReadFailure` record with `Kind`, `Message`, optional `VaultName` and `SecretName` per data-model.md Read failure fields in `src/SoloDevVault/Secrets/SecretReadFailure.cs` (XML documentation on public API per constitution V)
- [X] T008 Add `SecretReadOutcome` discriminated result (`Succeeded` / `Failed`) per data-model.md Read outcome in `src/SoloDevVault/Secrets/SecretReadOutcome.cs` (XML documentation on public API per constitution V)
- [X] T009 [P] Add internal `SecretReadMessages` with UK English fixed sentences per contracts/diagnostics.md in `src/SoloDevVault/Secrets/SecretReadMessages.cs`
- [X] T010 [P] Add internal `IRequiredSecretGateway` with prepare-sign-in and read-one-current-value operations per contracts/library.md in `src/SoloDevVault/Secrets/IRequiredSecretGateway.cs`
- [X] T011 [P] Add internal `SecretFailureClassifier` skeleton (type and method signatures only; full platform-signal mapping is T025) in `src/SoloDevVault/Secrets/SecretFailureClassifier.cs`
- [X] T012 Add sealed `RequiredSecretReader` with `ReadAsync(vaultName, secretNames, cancellationToken)` skeleton and internal constructor accepting `IRequiredSecretGateway` per contracts/library.md in `src/SoloDevVault/Secrets/RequiredSecretReader.cs` (XML documentation on public API per constitution V)
- [X] T013 Implement name validation in `RequiredSecretReader` using internal `ManifestNameValidator` in validation order vault, no secret names, secret name per data-model.md `Read request.VaultName` and `Read request.SecretNames` (first failing check only; no sign-in, no gateway)

**Checkpoint**: Illegal names return `Failed` with `VaultName`, `NoSecretNames`, or `SecretName` and fixed messages; gateway is never called.

---

## Phase 3: User Story 1 - Read the current values that were named (Priority: P1) MVP

**Goal**: A signed-in developer with access receives current secret values for named secrets only, in request order, with duplicate names collapsed to one vault GET.

**Independent Test**: Substitute gateway returns two values for two legal names; outcome is `Succeeded` with both entries in order; repeated name yields two entries and one gateway read per quickstart.md.

### Tests for User Story 1

- [X] T014 [P] [US1] Create `tests/SoloDevVault.Tests/Secrets/RequiredSecretReaderTests.cs` with xUnit v3 `Method_State_Expected` tests for two-name success, duplicate name, empty or multiline values (quickstart items 1-3), and `CurrentSecretValue.ToString()` not containing value text (quickstart item 8)
- [X] T015 [P] [US1] Add [US1] test asserting gateway is called only for distinct secret names in first-seen order in `tests/SoloDevVault.Tests/Secrets/RequiredSecretReaderTests.cs`

### Implementation for User Story 1

- [X] T016 [US1] Implement gateway prepare step after name checks; map prepare failure to `SecretReadOutcome.Failed` without throwing per contracts/library.md order of work step 2 in `src/SoloDevVault/Secrets/RequiredSecretReader.cs`
- [X] T017 [US1] Implement sequential read of distinct names in first-seen order; expand to one `CurrentSecretValue` per requested position preserving caller spelling per data-model.md `CurrentSecretValue.Name` and contracts/library.md step 3 in `src/SoloDevVault/Secrets/RequiredSecretReader.cs`
- [X] T018 [US1] Implement `CurrentSecretValue.ToString()` returning fixed label `CurrentSecretValue` without `Name` or `Value` per data-model.md `CurrentSecretValue` ToString rule and FR-011 in `src/SoloDevVault/Secrets/CurrentSecretValue.cs`
- [X] T019 [US1] Add or complete XML documentation on public members introduced in US1 (`RequiredSecretReader` read API and related public surface) per constitution V; Phase 2 public types are covered in T005-T008 and T012

**Checkpoint**: US1 tests pass with NSubstitute gateway; no secret value appears in test assertion messages.

---

## Phase 4: User Story 2 - Fail without revealing values (Priority: P1)

**Goal**: Every blocked case returns no values, uses fixed diagnostics only, rejects names before sign-in, and discards partial progress on first read failure.

**Independent Test**: quickstart.md items 4-7: each failure kind uses the matching sentence; sentinels in rejected input are absent from messages; mid-read failure returns zero values.

### Tests for User Story 2

- [X] T020 [P] [US2] Add name-check rejection tests with sentinel leakage asserts per quickstart.md item 4 in `tests/SoloDevVault.Tests/Secrets/RequiredSecretReaderTests.cs`
- [X] T021 [P] [US2] Add not-signed-in, not-allowed, no-current-value, vault-unreachable, unreadable, and partial-read failure tests per quickstart.md items 5-7 in `tests/SoloDevVault.Tests/Secrets/RequiredSecretReaderTests.cs`
- [X] T022 [P] [US2] Create `tests/SoloDevVault.Tests/Secrets/SecretFailureClassifierTests.cs` for HTTP status, error code, and inner-error code mapping per contracts/diagnostics.md platform signals table

### Implementation for User Story 2

- [X] T023 [US2] On first read failure, stop and return `Failed` with no values including any already retrieved per data-model.md Read outcome partial-success rule in `src/SoloDevVault/Secrets/RequiredSecretReader.cs`
- [X] T024 [US2] Map gateway failures to `SecretReadFailure` using `SecretReadMessages` and correct `VaultName` / `SecretName` presence per contracts/diagnostics.md kinds table; never surface SDK exception types to callers in `src/SoloDevVault/Secrets/RequiredSecretReader.cs`
- [X] T025 [US2] Complete `SecretFailureClassifier` for 401, 404 `SecretNotFound`, `SecretDisabled`, recognised forbidden inner codes, `VaultNotFound`, transport failures, and plain 403 unreadable per contracts/diagnostics.md in `src/SoloDevVault/Secrets/SecretFailureClassifier.cs`
- [X] T026 [US2] Ensure name-check failures leave `VaultName` and `SecretName` absent on `SecretReadFailure` per data-model.md Read failure `VaultName` and `SecretName` rules in `src/SoloDevVault/Secrets/RequiredSecretReader.cs`
- [X] T027 [US2] Propagate `OperationCanceledException` when `cancellationToken` is cancelled; do not return an outcome per contracts/library.md cancellation section in `src/SoloDevVault/Secrets/RequiredSecretReader.cs`

**Checkpoint**: US2 tests pass; messages never contain platform exception text or secret values.

---

## Phase 5: User Story 3 - Only the named secrets, as the developer (Priority: P2)

**Goal**: Production reads use `AzureCliCredential` and `SecretClient.GetSecretAsync` only; vault host follows Azure CLI cloud suffix allowlist; no hosted identity, list, or write paths.

**Independent Test**: Code review and gateway implementation: credential is `AzureCliCredential` only; only `GetSecretAsync` with null version is called; allowlisted suffixes from research.md; unsigned local sign-in fails as not signed in without using managed identity.

### Tests for User Story 3

- [X] T028 [P] [US3] Add test that public `RequiredSecretReader` parameterless constructor exists and internal constructor accepts substitute gateway in `tests/SoloDevVault.Tests/Secrets/RequiredSecretReaderTests.cs`

### Implementation for User Story 3

- [X] T029 [US3] Implement internal `AzureCliSecretGateway` using `AzureCliCredential`, `az cloud show` suffix allowlist per research.md, and `SecretClient.GetSecretAsync(name, version: null)` only in `src/SoloDevVault/Secrets/AzureCliSecretGateway.cs`
- [X] T030 [US3] Map credential failures to `NotSignedIn` without copying exception messages; map non-allowlisted suffix to `Unreadable` before named read per contracts/diagnostics.md in `src/SoloDevVault/Secrets/AzureCliSecretGateway.cs`
- [X] T031 [US3] Wire parameterless `RequiredSecretReader` constructor to `AzureCliSecretGateway`; dispose client per request per research.md in `src/SoloDevVault/Secrets/RequiredSecretReader.cs`
- [X] T032 [US3] Add a focused unit test (or source scan in test) that `src/SoloDevVault/Secrets/` references no manifest path, no file-write of values, no `SetSecret`/policy APIs, no `DefaultAzureCredential`/managed identity, and no `SecretClient` members other than `GetSecretAsync` (FR-001, FR-004-FR-006)

**Checkpoint**: Production gateway compiles; tests still use substitute only; optional live quickstart.md check remains manual.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: ADR, tech-stack alignment, and release gates.

- [X] T033 [P] Add accepted `adr/adr-0002-read-required-secrets.md` for R2 reader, `AzureCliCredential`, and the two Azure packages per plan.md (must ship in the same PR as the reader implementation per constitution IV)
- [X] T034 Update `adr/README.md` index for adr-0002
- [X] T035 Update open credential bullet in `docs/explanation/tech-stack.md` to record R2 uses `AzureCliCredential` per plan.md
- [X] T036 [P] Add namespace documentation for `SoloDevVault.Secrets` in `src/SoloDevVault/Secrets/NamespaceDoc.cs` (or equivalent) per project conventions
- [X] T037 Run `bash scripts/verify-no-em-dash.sh`, `dotnet format SoloDevVault.slnx --verify-no-changes`, `dotnet build SoloDevVault.slnx -c Release -warnaserror`, and `dotnet test SoloDevVault.slnx -c Release` per quickstart.md and AGENTS.md

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; blocks Foundational package compile.
- **Foundational (Phase 2)**: Depends on Setup; **blocks all user stories**.
- **User Story 1 (Phase 3)**: Depends on Foundational; MVP success path.
- **User Story 2 (Phase 4)**: Depends on Foundational; can overlap US1 once T016-T017 exist but failure mapping (T023-T026) needs US1 read loop.
- **User Story 3 (Phase 5)**: Depends on US1-US2 reader contract; production gateway can parallelise with late US2 tests once interface is stable.
- **Polish (Phase 6)**: Depends on desired user stories complete.

### User Story Dependencies

- **US1 (P1)**: After Phase 2; no dependency on US2 or US3 for substituted tests.
- **US2 (P1)**: After Phase 2; integrates with US1 read loop (T017 before T023).
- **US3 (P2)**: After US1 reader API is stable; does not block offline test suite.

### Within Each User Story

- Tests for a story may be written alongside implementation; quickstart scenarios define expected behaviour.
- Foundational types before reader behaviour.
- Classifier (T011, T025) before gateway exception mapping tests (T022).

### Parallel Opportunities

- Phase 1: T002 and T004 in parallel after T001.
- Phase 2: T005-T007, T009-T011 in parallel; T008 and T012 after types exist.
- US1: T014 and T015 in parallel; T018 independent of reader loop.
- US2: T020-T022 in parallel once foundational reader exists.
- US3: T028 parallel with gateway file; T033 and T036 in parallel in Polish.

---

## Parallel Example: User Story 1

```bash
# Tests (substitute gateway, no network):
# Task T014: two-name success, duplicate name, empty/multiline values
# Task T015: distinct-name gateway call order

# Types already from Phase 2; implementation sequence:
# T016 prepare step -> T017 read loop -> T018 ToString
```

---

## Parallel Example: User Story 2

```bash
# Tests in parallel:
# T020: name-check sentinels
# T021: gateway failure matrix
# T022: SecretFailureClassifier unit tests

# Implementation: T025 classifier completion before or with T024 reader mapping
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1 and Phase 2.
2. Complete Phase 3 (US1) with substitute gateway only.
3. **Stop and validate**: `dotnet test` covers quickstart items 1-3.
4. Demo in-memory read API without live Azure.

### Incremental Delivery

1. Setup + Foundational → name checks offline.
2. US1 → successful multi-secret read with substitute (MVP).
3. US2 → full failure and safety matrix offline.
4. US3 → wire live Azure CLI gateway for optional manual check.
5. Polish → ADR and CI gates.

### Parallel Team Strategy

1. One developer: Phases 1-2, then US1, then US2, then US3.
2. With two developers after Phase 2: Developer A US1 implementation; Developer B US2 tests and classifier (T022, T025).

---

## Notes

- Reuse `ManifestNameValidator`; do not duplicate name rules.
- Do not copy `Exception.Message`, response bodies, or headers into outcomes.
- Pin Azure package versions only in `Directory.Packages.props`; no additional packages.
- Optional live validation is described in quickstart.md and is not a CI task.