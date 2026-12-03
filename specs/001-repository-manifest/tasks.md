---
description: "Task list for Repository Manifest (slice R1)"
---

# Tasks: Repository Manifest

**Input**: Design documents from `/specs/001-repository-manifest/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/

**Tests**: Included per spec user scenarios, plan implementation notes, and quickstart.md. No mocks; use `Parse` with UTF-8 bytes and temporary directories for `ReadAsync`.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions

- Production: `src/SoloDevVault/Manifest/`
- Tests: `tests/SoloDevVault.Tests/Manifest/`
- Docs: `docs/reference/`, `adr/`

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Manifest module layout and removal of scaffold placeholders once the public API exists (placeholder removal is finalised in Polish after tests pass).

- [X] T001 Create `src/SoloDevVault/Manifest/` folder per plan.md project structure
- [X] T002 [P] Add namespace documentation comment in `src/SoloDevVault/Manifest/` establishing `SoloDevVault.Manifest` per contracts/library.md

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Immutable domain types, closed rule enumerations, fixed diagnostic sentences, and name validation shared by `Parse` and `ReadAsync`. No user story behaviour is complete until this phase finishes.

**Critical**: No user story phase work should merge without the reader entry points stubbed here.

- [X] T003 [P] Add `EnvironmentMapping` record with `EnvironmentVariableName` and `SecretName` per data-model.md `EnvironmentMapping.EnvironmentVariableName` and `EnvironmentMapping.SecretName` in `src/SoloDevVault/Manifest/EnvironmentMapping.cs`
- [X] T004 [P] Add `RepositoryManifest` record with `VaultName` and ordered `Mappings` (at least one entry when accepted) per data-model.md `RepositoryManifest.VaultName` and `RepositoryManifest.Mappings` in `src/SoloDevVault/Manifest/RepositoryManifest.cs`
- [X] T005 [P] Add `ManifestOutcomeKind`, `ManifestRule`, and `ManifestLocation` closed enums matching contracts/diagnostics.md in `src/SoloDevVault/Manifest/ManifestEnums.cs`
- [X] T006 [P] Add `ManifestDiagnostic` record per data-model.md `ManifestDiagnostic.Rule`, `ManifestDiagnostic.Location`, `ManifestDiagnostic.Message`, and `ManifestDiagnostic.EnvironmentVariableNames` in `src/SoloDevVault/Manifest/ManifestDiagnostic.cs`
- [X] T007 Add `ManifestOutcome` discriminated result per data-model.md manifest outcome invariants in `src/SoloDevVault/Manifest/ManifestOutcome.cs`
- [X] T008 [P] Add `ManifestDiagnosticMessages` with UK English fixed sentences per contracts/diagnostics.md message shape in `src/SoloDevVault/Manifest/ManifestDiagnosticMessages.cs`
- [X] T009 [P] Add `ManifestNameValidator` for vault, secret, and environment rules per data-model.md name rules table in `src/SoloDevVault/Manifest/ManifestNameValidator.cs`
- [X] T010 [P] Add ASCII-only case conflict comparison per research.md (map `A-Z` to `a-z` only) in `src/SoloDevVault/Manifest/ManifestAscii.cs`
- [X] T011 Add sealed `RepositoryManifestReader` with `FileName` (`solo-vault.json`), `MaxFileBytes` (`65536`), `Parse(ReadOnlySpan<byte>)`, and `ReadAsync` skeleton per contracts/library.md in `src/SoloDevVault/Manifest/RepositoryManifestReader.cs`
- [X] T012 Implement pre-JSON pipeline in `RepositoryManifestReader`: length and encoding per data-model.md File identity (maximum 65,536 bytes, UTF-8 with optional BOM stripped) and research.md throw-on-invalid UTF-8 decode in `src/SoloDevVault/Manifest/RepositoryManifestReader.cs`
- [X] T013 Implement internal `Utf8JsonReader` root-object walk with duplicate-key ordinal detection and `UnexpectedProperty` guard per research.md and contracts/repository-manifest.md in `src/SoloDevVault/Manifest/ManifestJsonParser.cs`

**Checkpoint**: Types compile; `Parse` returns `Empty` or `TooLarge` for boundary bytes; framework exceptions are not surfaced to callers.

---

## Phase 3: User Story 1 - Commit a vault and name map (Priority: P1) MVP

**Goal**: Accept a valid root `solo-vault.json` and expose the vault name and environment mappings in file order without secret values.

**Independent Test**: Parse the canonical JSON from spec.md; outcome is `Accepted` with `mark-dev-secrets` and both FreeAgent mappings in order.

### Tests for User Story 1

- [X] T014 [P] [US1] Create `tests/SoloDevVault.Tests/Manifest/RepositoryManifestReaderTests.cs` with xUnit v3 `Method_State_Expected` tests for canonical accept per quickstart.md
- [X] T015 [P] [US1] Add [US1] test asserting mapping order matches file order (e.g. keys `B` then `A`) in `tests/SoloDevVault.Tests/Manifest/RepositoryManifestReaderTests.cs`

### Implementation for User Story 1

- [X] T016 [US1] Implement `Parse` acceptance path: read `vault` string and `environment` object entries in file order into `RepositoryManifest` per data-model.md `RepositoryManifest.VaultName` and `RepositoryManifest.Mappings` (at least one mapping) in `src/SoloDevVault/Manifest/ManifestJsonParser.cs`
- [X] T017 [US1] Wire accepted `ManifestOutcome` factory in `src/SoloDevVault/Manifest/RepositoryManifestReader.cs`
- [X] T018 [US1] Implement `ReadAsync` happy path: combine `repositoryRoot` with `solo-vault.json`, read bytes, delegate to `Parse` in `src/SoloDevVault/Manifest/RepositoryManifestReader.cs`
- [X] T019 [US1] Add XML documentation on all new public members in `src/SoloDevVault/Manifest/*.cs` per constitution V

**Checkpoint**: US1 tests pass; canonical example matches contracts/library.md accepted result.

---

## Phase 4: User Story 2 - Reject values and unsafe diagnostics (Priority: P1)

**Goal**: Reject malformed, value-like, or oversized manifests with fixed diagnostics that never echo rejected text; treat a missing file as `Absent`.

**Independent Test**: Each invalid fixture in spec.md is `Rejected` with the expected rule and location; diagnostic text does not contain planted sentinels; empty directory returns `Absent`.

### Tests for User Story 2

- [X] T020 [P] [US2] Add file-level rejection fixtures (`Empty`, `TooLarge`, `NotUtf8`, `NotJsonObject`, `DuplicateKey`, `Unreadable` via temp dir) in `tests/SoloDevVault.Tests/Manifest/RepositoryManifestReaderRejectionTests.cs`
- [X] T021 [P] [US2] Add vault and environment rejection fixtures (URL vault, connection-string secret, illegal env name, over-long vault/secret/env per data-model.md name rules lengths, whitespace in names, non-ASCII characters) with sentinel leakage asserts in `tests/SoloDevVault.Tests/Manifest/RepositoryManifestReaderRejectionTests.cs`
- [X] T022 [P] [US2] Add `ReadAsync` absence test (no file → `Absent`, no diagnostic) per data-model.md manifest outcome `Absent` in `tests/SoloDevVault.Tests/Manifest/RepositoryManifestReaderReadTests.cs`

### Implementation for User Story 2

- [X] T023 [US2] Map pre-JSON failures to `Empty`, `TooLarge`, `NotUtf8` diagnostics per contracts/diagnostics.md in `src/SoloDevVault/Manifest/RepositoryManifestReader.cs`
- [X] T024 [US2] Map JSON structural failures to `NotJsonObject` and `DuplicateKey` without copying exception messages in `src/SoloDevVault/Manifest/ManifestJsonParser.cs`
- [X] T025 [US2] Implement vault rules: `VaultMissing`, `VaultNotText`, `VaultName` per contracts/diagnostics.md using `ManifestNameValidator` and data-model.md vault name shape
- [X] T026 [US2] Implement environment rules through `SecretName`: `EnvironmentMissing`, `EnvironmentNotObject`, `EnvironmentEmpty`, `EnvironmentName`, `EnvironmentValueNotText`, `SecretName` with allowed `EnvironmentVariableNames` on mapping failures per data-model.md `ManifestDiagnostic.EnvironmentVariableNames` in `src/SoloDevVault/Manifest/ManifestJsonParser.cs`
- [X] T027 [US2] Implement `ReadAsync` `Absent` for missing file or directory and `Unreadable` for I/O failures per research.md in `src/SoloDevVault/Manifest/RepositoryManifestReader.cs`
- [X] T028 [US2] Ensure first failing rule in contracts/diagnostics.md table order wins; catch and replace all parser exceptions at reader boundary per plan.md in `src/SoloDevVault/Manifest/RepositoryManifestReader.cs`

**Checkpoint**: US2 tests pass; no diagnostic contains rejected vault, secret, or file body text.

---

## Phase 5: User Story 3 - One vault, one shape (Priority: P2)

**Goal**: Reject extra properties and case-only duplicate names; allow identical secret name spellings shared by multiple environment variables.

**Independent Test**: `profiles` or unknown root property → `UnexpectedProperty`; `FOO`/`foo` → `EnvironmentCaseConflict`; `Token`/`token` secrets → `SecretCaseConflict` without secret text in message; two env vars mapping to the same secret spelling → accepted.

### Tests for User Story 3

- [X] T029 [P] [US3] Add unexpected property and empty-map rejection tests in `tests/SoloDevVault.Tests/Manifest/RepositoryManifestReaderShapeTests.cs`
- [X] T030 [P] [US3] Add shared-secret accept, secret name with consecutive hyphens accept (`freeagent--sandbox`), and case-conflict reject tests with leakage asserts per spec.md US3 edge cases in `tests/SoloDevVault.Tests/Manifest/RepositoryManifestReaderShapeTests.cs`

### Implementation for User Story 3

- [X] T031 [US3] Reject root `UnexpectedProperty` before reading values per contracts/repository-manifest.md in `src/SoloDevVault/Manifest/ManifestJsonParser.cs`
- [X] T032 [US3] After all mappings pass name rules, detect `EnvironmentCaseConflict` and `SecretCaseConflict` in file order per contracts/diagnostics.md in `src/SoloDevVault/Manifest/ManifestJsonParser.cs`
- [X] T033 [US3] Populate `EnvironmentVariableNames` and message text for case conflicts per data-model.md `ManifestDiagnostic.EnvironmentVariableNames` in `src/SoloDevVault/Manifest/ManifestDiagnosticFactory.cs`

**Checkpoint**: US3 tests pass; MVP slice R1 behaviour matches spec success criteria SC-003 through SC-005.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: ADR, published reference, scaffold removal, and repository quality gates.

- [X] T034 [P] Add Accepted ADR `adr/adr-0001-repository-manifest.md` recording in-process parser and no Azure dependency per plan.md
- [X] T035 [P] Update ADR index in `adr/README.md` for adr-0001-repository-manifest
- [X] T036 [P] Replace schema TBD illustration with normative content in `docs/reference/repository-manifest.md` aligned to contracts/repository-manifest.md and quickstart.md review check (SC-002)
- [X] T037 [P] Remove schema TBD wording from `docs/index.md` and `docs/reference/index.md`
- [X] T038 Remove `src/SoloDevVault/Placeholder.cs` and `tests/SoloDevVault.Tests/PlaceholderTests.cs` once manifest tests pass
- [X] T039 Run quickstart.md validation: `dotnet test SoloDevVault.slnx -c Release --filter "FullyQualifiedName~SoloDevVault.Tests.Manifest"`
- [X] T040 Run merge gates from AGENTS.md: `bash scripts/verify-no-em-dash.sh`, `dotnet format SoloDevVault.slnx --verify-no-changes`, `dotnet build SoloDevVault.slnx -c Release -warnaserror`, full Release test suite; confirm `src/SoloDevVault` has no Azure SDK package references (FR-012)

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup; **blocks all user stories**.
- **User Story 1 (Phase 3)**: Depends on Foundational; defines the happy path required by later stories.
- **User Story 2 (Phase 4)**: Depends on Foundational; extends parser and `ReadAsync`; can start after T013 if rejection plumbing is parallelised, but ships after US1 accept path is stable.
- **User Story 3 (Phase 5)**: Depends on Foundational and US2 name validation (T026); case conflicts run after per-mapping rules.
- **Polish (Phase 6)**: Depends on desired user stories complete (typically all three).

### User Story Dependencies

- **US1 (P1)**: No dependency on US2/US3 for acceptance behaviour.
- **US2 (P1)**: Independent test catalogue; reuses US1 types only.
- **US3 (P2)**: Builds on mapping collection from US1 and validators from US2.

### Within Each User Story

- Tests may be written alongside or immediately after the implementation they cover; assert rule, location, order, and sentinel absence per plan.md.
- Foundational models before parser logic; parser before `ReadAsync` file semantics.

### Parallel Opportunities

- Phase 1: T002 parallel with T001 after folder exists.
- Phase 2: T003–T006, T008–T010 are parallel records/helpers; T007 and T011–T013 serialize on reader/parser.
- Phase 3: T014 and T015 parallel; T016–T018 sequential on parser/reader.
- Phase 4: T020–T022 parallel test files; T023–T028 mostly same files - sequence by rule order.
- Phase 5: T029–T030 parallel tests; T031–T033 sequential on parser.
- Phase 6: T034–T037 documentation tasks parallel; T039–T040 after code complete.

---

## Parallel Example: User Story 1

```bash
# Tests in parallel (different concerns in same file, split methods):
# T014 canonical accept
# T015 mapping order

# Implementation sequence:
# T016 parser accept → T017 outcome wiring → T018 ReadAsync → T019 XML docs
```

---

## Parallel Example: User Story 2

```bash
# Test files in parallel:
# tests/.../RepositoryManifestReaderRejectionTests.cs  (T020, T021)
# tests/.../RepositoryManifestReaderReadTests.cs       (T022)

# Implementation: T023–T028 on reader/parser (coordinate rule order)
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1 and Phase 2.
2. Complete Phase 3 (US1).
3. **Stop and validate** canonical accept and `ReadAsync` on a temp repo root.
4. Demo an accepted manifest in a PR review context (SC-002).

### Incremental Delivery

1. Foundation → US1 (reviewable manifest) → US2 (safe rejection and absence) → US3 (shape and case rules) → Polish (ADR and docs).

### Parallel Team Strategy

- Developer A: Foundational types and name validator (T003–T010).
- Developer B: JSON parser skeleton (T013) then US1 accept path (T016).
- After checkpoint: Developer C: US2 rejection tests (T020–T022) while A completes diagnostics mapping (T023–T028).

---

## Notes

- Do not add NuGet packages; use `System.Text.Json.Utf8JsonReader` only (research.md).
- `OperationCanceledException` from `ReadAsync` propagates; it is not a `ManifestOutcome`.
- Rule failures never throw to callers (contracts/library.md).
- UK English in diagnostics; no em dash (constitution V).

---