---
description: "Task list for feature implementation"
---

# Tasks: `sv run`

**Input**: Design documents from `/specs/004-sv-run/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [quickstart.md](quickstart.md), [contracts/](contracts/)

**Tests**: User scenarios and [quickstart.md](quickstart.md) define the default suite behaviour. Composer tests use substitute gateways, temporary manifests, and `/bin/sh` on Linux without live Azure.

**Organization**: Tasks are grouped by user story so each story can be implemented and verified independently.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks in the same phase)
- **[Story]**: Maps to user stories in [spec.md](spec.md)

## Path Conventions

Single solution at repository root: `src/SoloDevVault`, `src/SoloDevVault.Cli`, `tests/SoloDevVault.Tests`, `docs/`, `adr/`.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Console host project and `Run` namespace scaffolding.

- [X] T001 [P] Add `SoloDevVault.Run` namespace documentation in `src/SoloDevVault/Run/NamespaceDoc.cs` (UK English, XML)
- [X] T002 Add `src/SoloDevVault.Cli/SoloDevVault.Cli.csproj` targeting `net10.0` with `OutputType` Exe, `AssemblyName` `sv`, project reference to `src/SoloDevVault/SoloDevVault.csproj`, and warnings as errors consistent with `src/SoloDevVault/SoloDevVault.csproj`
- [X] T003 Register `src/SoloDevVault.Cli/SoloDevVault.Cli.csproj` in `SoloDevVault.slnx` under `/src/`
- [X] T004 Add `src/SoloDevVault/Run/RunCommand.cs` with sealed `RunCommand` type, constructor storing `RepositoryManifestReader`, `RequiredSecretReader`, and `ChildProcessHost`, and `ExecuteAsync` signature per [contracts/library.md](contracts/library.md)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Complete `RunCommand` composer that all user stories depend on. No user story verification can pass until this phase is done.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

- [X] T005 Implement invocation checks in `src/SoloDevVault/Run/RunCommand.cs` per [data-model.md](data-model.md) `Invocation.Verb`, `Invocation.Program`, and `Invocation.Arguments`, writing the four pre-vault sentences from [contracts/diagnostics.md](contracts/diagnostics.md) and returning command failure exit code 1 per [data-model.md](data-model.md) `Command failure.Process exit code`
- [X] T006 Implement current-directory manifest read in `src/SoloDevVault/Run/RunCommand.cs` via `RepositoryManifestReader` with `Directory.GetCurrentDirectory()` only, per [data-model.md](data-model.md) `Accepted manifest.Path`, `Accepted manifest.Absent`, and `Accepted manifest.Rejected`; write `There is no manifest in the current directory.` or `ManifestDiagnostic.Message` only
- [X] T007 Implement secret read in `src/SoloDevVault/Run/RunCommand.cs` calling `RequiredSecretReader` with vault name and secret names in mapping order; on failure write `SecretReadFailure.Message` as the sole [data-model.md](data-model.md) `Command failure.Message`, and return [data-model.md](data-model.md) `Command failure.Process exit code` without starting a child; do not retain values in the parent environment per [data-model.md](data-model.md) `Mapped value.Value`
- [X] T008 Implement child start in `src/SoloDevVault/Run/RunCommand.cs` by zipping each mapping's environment variable name with the success value at the same index into `EnvironmentAssignment` per [data-model.md](data-model.md) `Mapped value.Environment name` and `contracts/library.md`; call `ChildProcessHost.RunAsync` without setting parent working directory or calling `Environment.SetEnvironmentVariable`
- [X] T009 Implement outcome mapping in `src/SoloDevVault/Run/RunCommand.cs`: on `Exited` return [data-model.md](data-model.md) `Child result.Exit status` and write nothing; on start failure write `ChildRunFailure.Message` as [data-model.md](data-model.md) `Command failure.Message` and return [data-model.md](data-model.md) `Command failure.Process exit code`; do not catch `OperationCanceledException` or generic `Exception`
- [X] T010 Add XML documentation on public members of `RunCommand` in `src/SoloDevVault/Run/RunCommand.cs`

**Checkpoint**: `RunCommand.ExecuteAsync` matches [contracts/command.md](contracts/command.md) order of work; build `SoloDevVault.csproj` succeeds.

---

## Phase 3: User Story 1 - Run the repository's command with its required values (Priority: P1) 🎯 MVP

**Goal**: Accepted manifest, successful secret read, and started program receive current values under mapped environment names in the current directory with the parent shell unchanged.

**Independent Test**: With substitute gateway values and `/bin/sh`, the child exits 0 only when both mapped names hold those values; the typed command and Solo Dev Vault stderr contain no secret text; parent environment and working directory are unchanged.

### Tests for User Story 1

- [X] T011 [P] [US1] Add `tests/SoloDevVault.Tests/Run/RunCommandCollection.cs` with `[CollectionDefinition(..., DisableParallelization = true)]` for tests that change current directory or process environment, mirroring `tests/SoloDevVault.Tests/ChildProcess/ChildProcessHostCollection.cs`
- [X] T012 [US1] Add success-path tests in `tests/SoloDevVault.Tests/Run/RunCommandTests.cs` using `RequiredSecretReader` with gateway substitute, temporary `solo-vault.json`, and `/bin/sh -c` asserting exit 0 when env values match, exit 3 when the script requests 3, no Solo Dev Vault stderr on success, and unchanged parent environment and directory (per [quickstart.md](quickstart.md) item 9 and spec US1)
- [X] T013 [P] [US1] Add tests in `tests/SoloDevVault.Tests/Run/RunCommandTests.cs` for empty [data-model.md](data-model.md) `Mapped value.Value` and for two environment names mapping to one secret name both receiving the same value (spec US1 scenarios 4-5)
- [X] T014 [P] [US1] Add test in `tests/SoloDevVault.Tests/Run/RunCommandTests.cs` that the shell keeps a pre-existing value for a mapped name while the child sees the secret value (spec US1 scenario 3)
- [X] T015 [P] [US1] Add test in `tests/SoloDevVault.Tests/Run/RunCommandTests.cs` that program arguments after the program name are passed through in order without shell interpretation (spec FR-006)

**Checkpoint**: User Story 1 independent test passes via `dotnet test` on Linux with no Azure.

---

## Phase 4: User Story 2 - Stop before the program starts, and do not reveal values (Priority: P1)

**Goal**: Every failure before the child starts returns exit code 1, one diagnostic line on stderr, no program start, and no secret value in messages or the parent environment.

**Independent Test**: Each failure mode in [quickstart.md](quickstart.md) items 1-8 and spec US2 returns 1, writes the exact sentence, and does not call the gateway when the manifest should not be read.

### Tests for User Story 2

- [X] T016 [P] [US2] Add invocation failure tests in `tests/SoloDevVault.Tests/Run/RunCommandTests.cs` for no words, first word not `run`, missing program, whitespace program, and program beginning with `-`, passing the same word list shape as `Program` → `RunCommand.ExecuteAsync` (including `run` when the host strips the executable name); assert exact [data-model.md](data-model.md) `Command failure.Message` sentences and [data-model.md](data-model.md) `Command failure.Process exit code` 1 with no manifest read ([quickstart.md](quickstart.md) items 1-3)
- [X] T017 [P] [US2] Add manifest absence test in `tests/SoloDevVault.Tests/Run/RunCommandTests.cs` for current directory without `solo-vault.json`, including a parent directory that contains a file, asserting gateway not called ([quickstart.md](quickstart.md) item 4, [data-model.md](data-model.md) `Accepted manifest.Path`)
- [X] T018 [US2] Add rejected-manifest test in `tests/SoloDevVault.Tests/Run/RunCommandTests.cs` asserting `ManifestDiagnostic.Message` only, exit 1, gateway not called, and a sentinel from the file absent from stderr ([quickstart.md](quickstart.md) item 5)
- [X] T019 [P] [US2] Add secret-read failure test in `tests/SoloDevVault.Tests/Run/RunCommandTests.cs` with substitute gateway failing the first mapped secret, asserting no child start, [data-model.md](data-model.md) `Command failure.Process exit code` 1, [data-model.md](data-model.md) `Command failure.Message` equal to `SecretReadFailure.Message` only, and no value in stderr or parent environment ([quickstart.md](quickstart.md) item 6)
- [X] T033 [P] [US2] Add secret-read diagnostic matrix in `tests/SoloDevVault.Tests/Run/RunCommandTests.cs` using the internal gateway substitute with `SecretGatewayFailure` for each `SecretReadFailureKind` exercised in `RequiredSecretReaderTests` (not signed in, not allowed, no current value, vault unreachable, and unreadable for ambiguous cases); assert exact reader messages per [contracts/diagnostics.md](contracts/diagnostics.md) and spec US2 scenarios 5-9, exit 1, and no child start ([quickstart.md](quickstart.md) item 7)
- [X] T034 [US2] Add multi-secret failure test in `tests/SoloDevVault.Tests/Run/RunCommandTests.cs` where the substitute returns the first mapped value then fails the second name in manifest order; assert no child start, exit 1, and no text from the successful read in parent environment or stderr (spec edge case, US2 scenario 6, [quickstart.md](quickstart.md) item 8)

**Checkpoint**: User Story 2 failure matrix passes offline.

---

## Phase 5: User Story 3 - Exit status, honest exposure, and console host (Priority: P1)

**Goal**: Child exit status is the process result when the program starts; start and pre-start failures return 1 without presenting it as the program's status; product docs state short-lived child-environment exposure (FR-013).

**Independent Test**: [quickstart.md](quickstart.md) items 9-10 and 12; spec US3 scenarios 1-5.

### Implementation for User Story 3

- [X] T020 [US3] Implement `src/SoloDevVault.Cli/Program.cs` constructing public `RepositoryManifestReader`, `RequiredSecretReader`, and `ChildProcessHost`, calling `RunCommand.ExecuteAsync` with `args`, `Console.Error`, and `CancellationToken.None`, returning the integer without catching exceptions or registering `Console.CancelKeyPress` per [contracts/command.md](contracts/command.md)

### Tests for User Story 3

- [X] T021 [P] [US3] Extend `tests/SoloDevVault.Tests/Run/RunCommandTests.cs` to assert start failure after successful substitute read prints the child host start sentence, exit 1, and excludes a sentinel secret from the message ([quickstart.md](quickstart.md) item 10)
- [X] T022 [P] [US3] Add documentation content test or static check in `tests/SoloDevVault.Tests/Run/RunCommandTests.cs` (or a small companion test file under `tests/SoloDevVault.Tests/Run/`) that `docs/reference/sv-run.md` contains the FR-013 exposure statement required by [quickstart.md](quickstart.md) item 12

### Documentation for User Story 3

- [X] T023 [P] [US3] Create `docs/reference/sv-run.md` with command behaviour and the FR-013 statement: values only in the program environment for its lifetime, inspection can read them, deliberate short-lived exposure not secure or invisible storage, shell unchanged, Solo Dev Vault does not keep values after exit
- [X] T024 [P] [US3] Align `docs/explanation/product.md` with `docs/reference/sv-run.md` without claiming environment values are secure or invisible storage
- [X] T025 [P] [US3] Update `docs/reference/child-process-host.md` to describe how `sv run` composes the host without contradicting FR-013

**Checkpoint**: `dotnet run --project src/SoloDevVault.Cli -- run …` returns child exit codes; reference page satisfies SC-005.

---

## Phase 6: User Story 4 - Same outcomes on Windows and Linux (Priority: P2)

**Goal**: Documented and tested parity for outcomes that do not require live Azure; WSL, Dev Container, and Codespace treated as Linux (FR-014).

**Independent Test**: Repeat US1-US3 offline checks on Windows and Linux; same exit codes and diagnostics where the platform allows `/bin/sh` or equivalent child tests.

- [X] T026 [P] [US4] Add cross-platform notes to `docs/reference/sv-run.md` for Windows versus Linux environment name matching and direct program start (no `.cmd`/`.bat` only names) per spec FR-006 and edge cases
- [X] T027 [US4] Ensure `tests/SoloDevVault.Tests/Run/RunCommandTests.cs` uses child programs portable on Linux CI (`/bin/sh`) and document Windows manual check in [quickstart.md](quickstart.md) optional live section where needed
- [X] T028 [P] [US4] Link `docs/reference/sv-run.md` from `docs/reference/index.md` and `docs/index.md` if other reference pages follow that pattern

**Checkpoint**: SC-006 satisfied by offline suite on Linux CI plus documented Windows validation path.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: ADR, static guardrails, and repository quality gates.

- [X] T029 [P] Add `adr/adr-0004-sv-run.md` (Status Accepted) recording the `SoloDevVault.Cli` host boundary and `RunCommand` composer per [research.md](research.md) and [plan.md](plan.md)
- [X] T030 Update `adr/README.md` index table with ADR 0004
- [X] T031 Add `tests/SoloDevVault.Tests/Run/RunCommandSourceConstraintsTests.cs` asserting `RunCommand` sources do not call `Environment.SetEnvironmentVariable`, `Process.Kill`, `Console.CancelKeyPress`, or `DefaultAzureCredential`, and do not catch `Exception` to emit `Exception.Message`; assert `src/SoloDevVault.Cli/Program.cs` constructs `RequiredSecretReader` only via the public constructor (Azure CLI credential), matching spec edge case for hosted application identity without developer sign-in ([quickstart.md](quickstart.md) item 11)
- [X] T032 Run `bash scripts/verify-no-em-dash.sh`, `dotnet format SoloDevVault.slnx --verify-no-changes`, `dotnet build SoloDevVault.slnx -c Release -warnaserror`, and `dotnet test SoloDevVault.slnx -c Release --no-build` from repository root

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; start immediately.
- **Foundational (Phase 2)**: Depends on Phase 1; **blocks** all user stories.
- **User Stories (Phases 3-6)**: Depend on Phase 2 completion. US2 tests can run in parallel with US1 once foundation exists; US3 needs foundation and benefits from US1/US2 tests; US4 is mostly documentation after US3 reference page exists.
- **Polish (Phase 7)**: Depends on desired user story phases being complete (minimum US1-US3 for MVP).

### User Story Dependencies

| Story | Priority | Depends on | Notes |
| --- | --- | --- | --- |
| US1 | P1 | Phase 2 | MVP happy path |
| US2 | P1 | Phase 2 | Independent failure tests |
| US3 | P1 | Phase 2 | Console `Program.cs` and `docs/reference/sv-run.md` |
| US4 | P2 | US3 reference doc | Cross-platform documentation and CI posture |

### Within Each User Story

- Tests are added after Phase 2 delivers `RunCommand` behaviour (tests may fail until T005-T009 are complete).
- US3 `Program.cs` (T020) should follow a green `RunCommand` composer.

### Parallel Opportunities

- Phase 1: T001 parallel with T002-T003 once csproj path is known.
- Phase 2: Sequential within `RunCommand.cs` (T005-T009) to avoid merge conflicts.
- US1: T013, T014, T015 parallel after T012 scaffold exists.
- US2: T016, T017, T019, T033 parallel after T011; T018 and T034 need two-name manifest fixtures.
- US3: T023, T024, T025 parallel; T021, T022 parallel after tests file exists.
- US4: T026, T028 parallel.
- Polish: T029, T031 parallel; T032 last.

---

## Parallel Example: User Story 1

```bash
# After T012 scaffold:
# Developer A: T013 empty value and duplicate secret mapping
# Developer B: T014 parent shell value preserved
# Developer C: T015 argument order
```

---

## Parallel Example: User Story 2

```bash
# After T011 collection exists:
# Developer A: T016 invocation matrix
# Developer B: T017 missing manifest with parent file present
```

---

## Implementation Strategy

### MVP First (User Story 1)

1. Complete Phase 1 and Phase 2.
2. Complete Phase 3 (US1 tests prove the workflow).
3. **Stop and validate** with `dotnet test` per [quickstart.md](quickstart.md).

### Incremental Delivery

1. Foundation → US1 (run with secrets) → demo.
2. Add US2 (safe failures) → contributor confidence.
3. Add US3 (`sv` CLI + exposure docs) → product-complete slice.
4. Add US4 (platform notes) → epic SC-006.
5. Polish → merge-ready.

### Parallel Team Strategy

1. One developer finishes Phase 2.
2. Then parallel: US1 tests, US2 tests, US3 docs draft.
3. Integrate `Program.cs` and run full suite before Polish.

---

## Notes

- Do not add NuGet packages ([plan.md](plan.md)).
- Reuse diagnostics from R1, R2, and R3; do not invent new failure sentences ([contracts/diagnostics.md](contracts/diagnostics.md)).
- Secret text never appears on `RunCommand` result types ([data-model.md](data-model.md)).
- Optional live validation remains in [quickstart.md](quickstart.md); not a task gate.