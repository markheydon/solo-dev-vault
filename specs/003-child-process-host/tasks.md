---
description: "Task list for Child Process Host (slice R3)"
---

# Tasks: Child Process Host

**Input**: Design documents from `/specs/003-child-process-host/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: Included per plan.md implementation notes and quickstart.md. Real child processes on Linux CI; no Azure and no mocks for process behaviour.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions

- Production: `src/SoloDevVault/ChildProcess/`
- Tests: `tests/SoloDevVault.Tests/ChildProcess/`
- Docs: `adr/`

---

## Extension Hooks

**Optional Pre-Hook**: git
Command: `/speckit-git-commit`
Description: Auto-commit before task generation

Prompt: Commit outstanding changes before task generation?
To execute: `/speckit-git-commit`

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Child process module layout and test project wiring per plan.md.

- [X] T001 Create `src/SoloDevVault/ChildProcess/` folder per plan.md project structure
- [X] T002 [P] Add `NamespaceDoc` for `SoloDevVault.ChildProcess` in `src/SoloDevVault/ChildProcess/NamespaceDoc.cs` matching the style of `src/SoloDevVault/Manifest/NamespaceDoc.cs`
- [X] T003 [P] Create `tests/SoloDevVault.Tests/ChildProcess/` folder per plan.md project structure

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Public outcome types, fixed diagnostics, and pre-start validation. No `Process.Start` until User Story 1.

**Critical**: No user story phase work should merge without `ChildProcessHost.RunAsync` returning `Failed` for missing program, illegal environment name, and duplicate names using contracts/diagnostics.md messages only.

- [X] T004 [P] Add `ChildRunFailureKind` closed enum matching contracts/diagnostics.md kinds in `src/SoloDevVault/ChildProcess/ChildRunFailureKind.cs` (XML documentation on public API per constitution V)
- [X] T005 [P] Add `EnvironmentAssignment` record with `Name` and `Value` per data-model.md `Environment assignment.Name` and `Environment assignment.Value` in `src/SoloDevVault/ChildProcess/EnvironmentAssignment.cs` (XML documentation on public API per constitution V)
- [X] T006 [P] Add `ChildRunFailure` record with `Kind`, `Message`, and optional `ProgramName`, `FirstEnvironmentName`, and `SecondEnvironmentName` per data-model.md Run failure fields in `src/SoloDevVault/ChildProcess/ChildRunFailure.cs` (XML documentation on public API per constitution V)
- [X] T007 Add `ChildRunOutcome` discriminated result (`Exited` / `Failed`) per data-model.md Child run outcome in `src/SoloDevVault/ChildProcess/ChildRunOutcome.cs` (XML documentation on public API per constitution V)
- [X] T008 [P] Add internal `ChildRunMessages` with UK English fixed sentences built by concatenation per contracts/diagnostics.md and data-model.md Run failure `Message` in `src/SoloDevVault/ChildProcess/ChildRunMessages.cs`
- [X] T009 Add sealed `ChildProcessHost` with public parameterless constructor and `RunAsync` skeleton per contracts/library.md and FR-001 (caller-supplied run only; no manifest or Azure) in `src/SoloDevVault/ChildProcess/ChildProcessHost.cs` (XML documentation on public API per constitution V)
- [X] T010 Implement validation order step 1 in `ChildProcessHost.RunAsync`: reject when `program` is null, empty, or whitespace only per data-model.md `Run request.Program` and return `Failed` with kind `Program` and message `The program is missing.` in `src/SoloDevVault/ChildProcess/ChildProcessHost.cs`
- [X] T011 Implement validation order step 2 in `ChildProcessHost.RunAsync`: reject first illegal or null environment name using `ManifestNameValidator.IsValidEnvironmentName` per data-model.md `Environment assignment.Name` and FR-002; return `Failed` with kind `EnvironmentName` only when program was accepted in `src/SoloDevVault/ChildProcess/ChildProcessHost.cs`
- [X] T012 Implement validation order step 3 in `ChildProcessHost.RunAsync`: reject first duplicate pair under ordinal ignore-case per data-model.md name rules and data-model.md Run failure `FirstEnvironmentName` / `SecondEnvironmentName`; return `Failed` with kind `Duplicate` after every name passes step 2 in `src/SoloDevVault/ChildProcess/ChildProcessHost.cs`

**Checkpoint**: Blank program, illegal name, and `PATH`/`Path` duplicates return fixed failures with no process started.

---

## Phase 3: User Story 1 - Run a command with supplied values (Priority: P1) MVP

**Goal**: Start one program with caller arguments and environment assignments; the child reads supplied values; the parent shell environment and working directory stay unchanged; standard streams inherit from the parent.

**Independent Test**: Run `/bin/sh` with a script that exits 0 only when a supplied name has a known value; after `RunAsync`, the parent process does not define that name (quickstart.md item 6 and spec US1).

### Tests for User Story 1

- [X] T013 [P] [US1] Add `[Collection("ChildProcessMutating")]` (or equivalent) so tests that read or write process environment or current directory do not run in parallel in `tests/SoloDevVault.Tests/ChildProcess/ChildProcessHostCollection.cs`
- [X] T014 [P] [US1] Create `tests/SoloDevVault.Tests/ChildProcess/ChildProcessHostTests.cs` with `Method_State_Expected` tests: child sees one assignment, parent keeps prior value on replacement, parent directory unchanged, arguments with space and `|` pass as single entries, zero assignments still starts the program per data-model.md `Run request.Environment`, child sees empty text when `Environment assignment.Value` is `""` per FR-005 and data-model.md, per quickstart.md items 6-7
- [X] T015 [P] [US1] Add [US1] test asserting internal start info uses `UseShellExecute` false, leaves all three redirects false (inherited stdio per FR-006; no pipe relay), leaves working directory unset, and copies `ArgumentList` in order per quickstart.md item 8 in `tests/SoloDevVault.Tests/ChildProcess/ChildProcessHostTests.cs`

### Implementation for User Story 1

- [X] T016 [P] [US1] Add internal start-info builder (visible to `SoloDevVault.Tests` via existing `InternalsVisibleTo`) that sets `UseShellExecute` false, `ArgumentList`, inherited redirects, and unset working directory per contracts/library.md and research.md in `src/SoloDevVault/ChildProcess/ChildProcessHost.cs`
- [X] T017 [US1] When `Run request.Environment` has one or more assignments, copy parent environment into `ProcessStartInfo.Environment` and set each accepted name to its value; store null `Environment assignment.Value` as empty text per data-model.md `Run request.Environment`, data-model.md `Environment assignment.Value`, and research.md in `src/SoloDevVault/ChildProcess/ChildProcessHost.cs`
- [X] T018 [US1] When `Run request.Environment` is null, empty, or has zero assignments, do not touch `ProcessStartInfo.Environment` so the runtime inherits the parent block per data-model.md `Run request.Environment` and research.md in `src/SoloDevVault/ChildProcess/ChildProcessHost.cs`
- [X] T019 [US1] Implement accepted-path `Process.Start` and `WaitForExitAsync()` with no cancellation token; return `Exited` with `ExitCode` per contracts/library.md steps 5-6 and FR-007 automated subset (wait until exit, no host timeout, no forced termination) in `src/SoloDevVault/ChildProcess/ChildProcessHost.cs`
- [X] T020 [US1] Implement `EnvironmentAssignment.ToString()` and debugger display as fixed label `EnvironmentAssignment` without `Value` per data-model.md Environment assignment and FR-010 in `src/SoloDevVault/ChildProcess/EnvironmentAssignment.cs`

**Checkpoint**: US1 tests pass on Linux; parent environment and directory match pre-call state after success.

---

## Phase 4: User Story 2 - The result is the child's exit status (Priority: P1)

**Goal**: Report real exit codes for programs that start; map every start or wait failure to `StartFailed` with no exit code; reject null arguments and null-character values before `Process.Start`.

**Independent Test**: `/bin/sh` returns 0 and 3 as `Exited`; a missing executable returns `StartFailed` with no exit code; messages omit sentinel values (quickstart.md item 5 and spec US2).

### Tests for User Story 2

- [X] T021 [P] [US2] Add exit-code tests: status 0 and status 3 as `Exited`, non-existent program as `StartFailed` without exit code, sentinel value absent from message per quickstart.md item 5 in `tests/SoloDevVault.Tests/ChildProcess/ChildProcessHostTests.cs`
- [X] T022 [P] [US2] Add pre-start `StartFailed` tests: value containing `U+0000` and null argument entry per data-model.md `Environment assignment.Value` and data-model.md `Run request.Arguments`; add one test where a multiline `Environment assignment.Value` is delivered unchanged when the OS accepts it (FR-005); OS rejection paths remain covered by T024 / quickstart in `tests/SoloDevVault.Tests/ChildProcess/ChildProcessHostTests.cs`

### Implementation for User Story 2

- [X] T023 [US2] Before `Process.Start`, return `StartFailed` when any accepted value contains `U+0000` or any argument is null per contracts/library.md step 4 and data-model.md `Run request.Arguments` in `src/SoloDevVault/ChildProcess/ChildProcessHost.cs`
- [X] T024 [US2] Catch all exceptions from `Process.Start` and `WaitForExitAsync`; map to `StartFailed` with concatenated start sentence and caller `ProgramName`; never copy `Exception.Message` per contracts/library.md and FR-008 in `src/SoloDevVault/ChildProcess/ChildProcessHost.cs`
- [X] T025 [US2] Dispose the `Process` after reading `ExitCode`; do not call `Kill`, `CloseMainWindow`, or timed wait per research.md in `src/SoloDevVault/ChildProcess/ChildProcessHost.cs`
- [X] T026 [US2] Override `ToString` on `ChildRunOutcome` and `ChildRunFailure` to fixed type names only per data-model.md and contracts/library.md in `src/SoloDevVault/ChildProcess/ChildRunOutcome.cs` and `src/SoloDevVault/ChildProcess/ChildRunFailure.cs`

**Checkpoint**: US2 tests pass; start failures never expose platform exception text or supplied values.

---

## Phase 5: User Story 3 - Supplied values stay out of the shell and out of Solo Dev Vault (Priority: P1)

**Goal**: Fixed rejection and start messages never carry supplied values; program check wins over environment-name check; duplicate message includes both names only.

**Independent Test**: quickstart.md items 1-4 and 10: sentinels in bad input or failed start are absent from messages; successful run leaves shell unchanged (spec US3 and SC-002).

### Tests for User Story 3

- [X] T027 [P] [US3] Add rejection tests: blank program with sentinel in program text; illegal environment name with sentinels in name and value; `PATH` then `Path` duplicate with value sentinels per quickstart.md items 1-3 in `tests/SoloDevVault.Tests/ChildProcess/ChildProcessHostTests.cs`
- [X] T028 [P] [US3] Create `tests/SoloDevVault.Tests/ChildProcess/ChildProcessSourceConstraintsTests.cs` asserting ChildProcess sources do not reference `Kill`, `cmd.exe`, `SetEnvironmentVariable`, stream redirects, or `solo-vault.json` per quickstart.md item 9
- [X] T029 [P] [US3] Add test that `EnvironmentAssignment.ToString()` does not contain the value per quickstart.md item 10 in `tests/SoloDevVault.Tests/ChildProcess/ChildProcessHostTests.cs`

### Implementation for User Story 3

- [X] T030 [US3] Ensure `Program` and `EnvironmentName` failures never set `ProgramName` or environment-name fields on `ChildRunFailure` and never echo rejected text per data-model.md Run failure in `src/SoloDevVault/ChildProcess/ChildProcessHost.cs`
- [X] T031 [US3] Build duplicate message with both spellings via `ChildRunMessages` concatenation; assert no value fields on failure per contracts/diagnostics.md in `src/SoloDevVault/ChildProcess/ChildRunMessages.cs`
- [X] T032 [US3] Ensure `ChildProcessHost` never calls `Environment.SetEnvironmentVariable`, never modifies parent working directory, never persists or exports assignment values after exit (FR-011), and never places a supplied value on `ArgumentList` or the program name per FR-009, FR-010, and research.md in `src/SoloDevVault/ChildProcess/ChildProcessHost.cs`

**Checkpoint**: US3 tests pass; quickstart leakage asserts hold for rejections and start failures.

---

## Phase 6: User Story 4 - The same outcomes on Windows and Linux (Priority: P2)

**Goal**: Behaviour matches contracts on both platforms; WSL and Dev Container count as Linux; Windows-only batch shim cases fail as `StartFailed` without starting `cmd.exe`.

**Independent Test**: Repeat US1-US3 checks on Windows where applicable; on Linux CI, `.cmd` test is skipped; when OS is Windows, temporary `.cmd` expects `StartFailed` without sentinel value in message (quickstart.md Windows paragraph and spec US4).

### Tests for User Story 4

- [X] T033 [P] [US4] Add Windows-only test (skipped on Linux) that targets a name resolving only to `.cmd` or `.bat` and expects `StartFailed` with sentinel value absent from message per quickstart.md and clarifications in `tests/SoloDevVault.Tests/ChildProcess/ChildProcessHostTests.cs`
- [X] T034 [P] [US4] Document in test comments that WSL, Dev Container, and Codespace run the Linux path per FR-012 in `tests/SoloDevVault.Tests/ChildProcess/ChildProcessHostTests.cs`

### Implementation for User Story 4

- [X] T035 [US4] Confirm host does not search `PATHEXT`, does not launch `cmd.exe`, and relies on direct `CreateProcess` / fork-exec failure for batch-only names per research.md and FR-004 in `src/SoloDevVault/ChildProcess/ChildProcessHost.cs`
- [X] T036 [US4] Use platform-appropriate environment name replacement (ordinal on Linux, ignore-case on Windows) only when writing `ProcessStartInfo.Environment` per FR-004 and research.md in `src/SoloDevVault/ChildProcess/ChildProcessHost.cs`

**Checkpoint**: Default `dotnet test` on Ubuntu passes; Windows batch case is covered when run on Windows.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: ADR, index, and merge gates per constitution IV and V.

- [X] T037 [P] Add Accepted ADR `adr/adr-0003-child-process-host.md` documenting public host types, no-shell decision, and outcome model per plan.md structure decision
- [X] T038 [P] Update `adr/README.md` index to include adr-0003-child-process-host
- [X] T039 Run `bash scripts/verify-no-em-dash.sh`, `dotnet format SoloDevVault.slnx --verify-no-changes`, `dotnet build SoloDevVault.slnx -c Release -warnaserror`, and `dotnet test SoloDevVault.slnx -c Release --no-build` per quickstart.md and AGENTS.md
- [X] T040 Complete XML documentation on any remaining undocumented public members under `src/SoloDevVault/ChildProcess/` per constitution V
- [X] T041 [P] **Merge blocker**: complete quickstart.md manual steps for FR-007 scenarios 5-6 (developer stop without host kill; long-running child when stop is ignored) and SC-001 five-second smoke on an immediate exit child; record results in the PR checklist. The default `dotnet test` suite does not simulate Ctrl+C or encode latency (plan.md Testing).

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately
- **Foundational (Phase 2)**: Depends on Setup - **blocks** all user stories
- **User Story 1 (Phase 3)**: Depends on Foundational - delivers MVP run path
- **User Story 2 (Phase 4)**: Depends on US1 start/wait path - extends failure and exit mapping
- **User Story 3 (Phase 5)**: Depends on Foundational validation; rejection tests need T010-T012 only; sentinel-on-`StartFailed` tests need US2 (T024) before they are meaningful
- **User Story 4 (Phase 6)**: Depends on US1-US3 behaviour; Windows test is additive
- **Polish (Phase 7)**: Depends on desired user stories complete

### User Story Dependencies

- **User Story 1 (P1)**: After Foundational - no dependency on US2-US4 for core success path
- **User Story 2 (P1)**: After US1 `Process.Start` / wait exist - independently testable via `/bin/sh` and fake program names
- **User Story 3 (P1)**: After Foundational for validation failures; after US2 (T024) for start-failure leakage tests that use a failed `Process.Start`
- **User Story 4 (P2)**: After US1-US3 - platform parity and Windows skip attributes

### Within Each User Story

- Tests may be written before or with implementation per repository convention; quickstart items define expected behaviour
- Foundational types before host logic
- US1 before US2 exit-code and exception mapping on the live start path
- Polish ADR with or immediately before merge

### Parallel Opportunities

- T002 and T003 (Setup)
- T004-T008 (Foundational types and messages)
- T013-T015 (US1 tests, after T009-T012)
- T021-T022 and T027-T029 (US2 and US3 tests in different files)
- T033-T034 (US4 tests)
- T037-T038 (ADR and index)

---

## Parallel Example: User Story 1

```bash
# After Foundational checkpoint:
# Implement start-info builder (T016) while another contributor adds collection + tests (T013-T014)
# T015 can assert start-info flags once T016 exposes the internal builder
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational (CRITICAL - blocks all stories)
3. Complete Phase 3: User Story 1
4. **STOP and VALIDATE**: quickstart.md items 6-8 on Linux
5. Add US2-US3 before merge if full R3 slice is required

### Incremental Delivery

1. Setup + Foundational → rejections work without starting processes
2. User Story 1 → child sees assignments; parent unchanged (MVP run hand-off)
3. User Story 2 → exit codes and start failures distinguished
4. User Story 3 → leakage and source constraints locked
5. User Story 4 → Windows batch parity
6. Polish → ADR and CI gates

### Parallel Team Strategy

1. Team completes Setup + Foundational together
2. One developer: US1 implementation (T016-T019)
3. Another: US1-US3 tests (T014-T015, T021-T022, T027-T029) after T010-T012
4. Converge on US2-US3 host changes, then US4 and Polish

---

## Notes

- No new NuGet packages (plan.md and constitution)
- Do not parse `solo-vault.json`, call Azure, or add CLI in this slice
- `[P]` tasks touch different files where possible
- Sentinel strings in tests must not resemble real secrets
- Commit after each task or logical group when using `/do-implement`
- SC-001 timing is a documented smoke bound, not a default CI assertion; immediate-child runs in the suite are the functional stand-in (quickstart.md)