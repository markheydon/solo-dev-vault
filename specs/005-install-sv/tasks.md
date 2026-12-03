---

description: "Task list for Install sv feature implementation"

---

# Tasks: Install `sv`

**Input**: Design documents from `/specs/005-install-sv/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)

**Tests**: Included per [plan.md](plan.md) and [quickstart.md](quickstart.md); default suite stays offline (no Key Vault, no GitHub).

**Organization**: Tasks are grouped by user story so each story can be implemented and validated independently where the design allows.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: User story label for story phases only

## Path Conventions

Single repository: `src/`, `tests/`, `scripts/`, `docs/`, `adr/`, `.github/workflows/` at repository root (per [plan.md](plan.md)).

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Architecture record, local build identity, and release documentation baseline.

- [X] T001 Add accepted ADR for release layout and user-local install in `adr/adr-0005-install-sv.md`
- [X] T002 Amend `adr/adr-0004-sv-run.md` with a line that executable dispatch for `--version`, bare invocation, and unknown commands is ADR-0005; update `adr/README.md` index
- [X] T003 [P] Set assembly informational version `1.0.0+source` for local builds in `src/SoloDevVault.Cli/SoloDevVault.Cli.csproj` per `data-model.md` **Release identity** (`sv 1.0.0+source`)
- [X] T004 [P] Document finished-release asset names and `SHA256SUMS` layout in `plan/RELEASE.md` and cross-link R5 in `VERSIONING.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Executable dispatch, install/removal scripts, and release publishing. No user story is complete until this phase is done.

**⚠️ CRITICAL**: User story work that depends on a real GitHub download still needs T007; fixture-based tests can proceed after T008–T011.

- [X] T005 Implement `SoloDevVault.Run.SvEntry` in `src/SoloDevVault/Run/SvEntry.cs` per `contracts/command.md` (bare hint, `--version`, unknown refusal, then `run` delegate only)
- [X] T006 Refactor `src/SoloDevVault.Cli/Program.cs` to read informational version, call `SvEntry`, and construct `RunCommand` with Azure types only when the first word is `run` (per [plan.md](plan.md) implementation notes)
- [X] T007 Extend `.github/workflows/release.yml` to `dotnet publish` four RIDs, rename hosts to contract asset names, emit `SHA256SUMS`, and upload to the tag release per `contracts/release-assets.md` and `data-model.md` **Release asset**
- [X] T008 [P] Implement `scripts/install-sv.sh` per `contracts/install.md` including fixture variables `SV_INSTALL_FIXTURE`, `SV_INSTALL_HOME`, and `SV_INSTALL_RID`; honour `data-model.md` **Installed command**, **Install receipt** (`product`, `binary`), and **Current release** ordering
- [X] T009 [P] Implement `scripts/uninstall-sv.sh` per `contracts/install.md` removal order (rename commit point, fixed destinations only)
- [X] T010 [P] Implement `scripts/Install-Sv.ps1` mirroring `contracts/install.md` for Windows paths in `data-model.md` **Installed command** and **Install receipt** (`product`, `binary`); honour **Current release** ordering like T008
- [X] T011 [P] Implement `scripts/Uninstall-Sv.ps1` mirroring `contracts/install.md` removal order for Windows

**Checkpoint**: `SvEntry` is testable in isolation; bash install/removal runs in fixture mode; tagging publishes four assets plus checksums.

---

## Phase 3: User Story 1 - Install `sv` and run it by name (Priority: P1) 🎯 MVP

**Goal**: After published install steps, a new terminal starts `sv` by name; `sv --version` works without SDK, manifest, or Azure; `sv run` still follows R4.

**Independent Test**: On a machine without `sv` and without the .NET SDK, follow only published install steps; new terminal runs `sv --version` successfully; in an app repo with manifest and SDK, `sv run` behaves as R4.

### Implementation for User Story 1

- [X] T012 [P] [US1] Add `tests/SoloDevVault.Tests/Run/SvEntryTests.cs` covering `contracts/command.md` dispatch rows (no words, `--version`, unknown words, `run` delegates) per `quickstart.md` items 1–4
- [X] T013 [US1] Add `docs/how-to/install-sv.md` with Windows PowerShell and Linux bash published steps (save script, run local file, new-terminal note) per `contracts/install.md` **Published steps**; state that default CI runs bash install fixtures only and that Windows script parity is validated via T031 and adoptor docs until optional Windows automation exists (SC-004)
- [X] T014 [US1] Update `docs/tutorial/getting-started.md` to include per-environment install steps, then clone, `az login`, and `sv run`; must not tell adopters to clone Solo Dev Vault to obtain `sv` (FR-012, SC-003 trace for the post-install epic)
- [X] T015 [US1] Update `docs/reference/sv-run.md` so executable-level rows (`--version`, bare invocation, unknown commands) match `SvEntry` and `contracts/command.md` instead of R4 composer-only text

**Checkpoint**: Docs describe install; default tests prove entry dispatch; adopters can follow getting started after first finished release exists.

---

## Phase 4: User Story 2 - Install stays away from secrets, and a failed install stays clean (Priority: P1)

**Goal**: Install, checksum check, bare `sv`, unknown commands, and removal never expose secrets or touch the app repo; failed install leaves prior good `sv` or no broken command.

**Independent Test**: Install signed out with no repo open; transcripts contain no vault or secret names; checksum or release failures explain the block and do not add a new `sv`.

### Implementation for User Story 2

- [X] T016 [P] [US2] Add `tests/SoloDevVault.Tests/Run/InstallScriptTests.cs` with bash fixtures under `tests/SoloDevVault.Tests/Run/Fixtures/install/` (skip when `bash` absent) per `quickstart.md` items 6–11 and 15, including Linux missing `$HOME/.local/bin` on `PATH` (`sv cannot be started by name.`), PATH precedence, and `The name sv is already taken.` for `contracts/install.md` install steps 2 and 4–5 (FR-002, FR-009)
- [X] T017 [US2] Extend `InstallScriptTests.cs` for checksum failure leaving an existing good `sv` byte-for-byte and message `The release cannot be obtained. The checksum check failed.` per `contracts/install.md`
- [X] T018 [US2] Extend `InstallScriptTests.cs` to assert install transcripts never contain a sentinel vault or secret name and never write under a sample application directory fixture
- [X] T019 [P] [US2] Extend `SvEntryTests.cs` so `sv --version` with identity `1.0.0+source` output line contains no vault or secret name (`quickstart.md` item 5)

**Checkpoint**: Default `dotnet test` proves offline safety and clean failure without Azure or GitHub.

---

## Phase 5: User Story 3 - The same outcome on each supported machine (Priority: P2)

**Goal**: Documented install works on Windows, WSL, Dev Container, and Codespace; separate installs per OS/processor; opening a repo does not install `sv`.

**Independent Test**: Install on Windows and separately on Linux (WSL, Dev Container, or Codespace) on x64 and arm64 without SDK; environments not installed still cannot start published `sv`.

### Implementation for User Story 3

- [X] T020 [P] [US3] Document Windows versus WSL, Dev Container, and Codespace as separate install targets and processor-specific assets in `docs/how-to/install-sv.md` (FR-002, FR-003)
- [X] T021 [US3] Map host to `data-model.md` **Supported environment** fields **Operating system** and **Processor**, then **Runtime identifier** (`win-x64`, `win-arm64`, `linux-x64`, or `linux-arm64`); fail with `The release cannot be obtained.` when the processor is unsupported
- [X] T022 [US3] Add Linux install guard when `$HOME/.local/bin` is not on `PATH` with message `sv cannot be started by name.` per `contracts/install.md`, `data-model.md` **Installed command.PATH**, and fixture coverage in `quickstart.md` item 6
- [X] T023 [P] [US3] Add fixture test in `InstallScriptTests.cs` that `SV_INSTALL_RID` selects each Linux identifier asset name from `data-model.md` **Release asset** table

**Checkpoint**: Docs and script RID logic match all four supported combinations; no cross-environment install implied.

---

## Phase 6: User Story 4 - See the release, replace it, and remove it (Priority: P2)

**Goal**: `sv --version` shows identity; repeat install upgrades to newest finished release without downgrade; offline removal removes only this install.

**Independent Test**: Install, read version, upgrade when newer; offline removal; absent install removal message; interrupted removal keeps good binary; another `sv` on PATH survives removal.

### Implementation for User Story 4

- [X] T024 [P] [US4] Extend `InstallScriptTests.cs` for same-version reinstall, newer-installed no-downgrade (`sv <identity> is already installed.`), and preview receipt replaced by finished candidate per `quickstart.md` item 12 and `data-model.md` **Current release**
- [X] T025 [US4] Extend `InstallScriptTests.cs` for offline uninstall (`sv was removed.`, second run `sv was not installed.`, sibling `sv` outside install path preserved) per `quickstart.md` item 13
- [X] T026 [US4] Extend `InstallScriptTests.cs` for interrupted removal before rename leaving previous `sv` runnable per `quickstart.md` item 14 and `contracts/install.md` removal commit point
- [X] T027 [US4] Document published removal steps (run copied script, offline success, new-terminal note) in `docs/how-to/install-sv.md` and link from `docs/tutorial/getting-started.md`
- [X] T028 [P] [US4] Copy uninstall script into support directory on install in `scripts/install-sv.sh` and `scripts/Install-Sv.ps1` per `research.md` removal decision and `data-model.md` **Install receipt** write timing (after binary rename)

**Checkpoint**: Upgrade, no-downgrade, and offline removal behaviour covered by fixtures and docs.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Contributor path, release docs, and repository quality gates.

- [X] T029 [P] Confirm contributor source-run steps in `CONTRIBUTING.md` remain contributor-only and are labelled accordingly (FR-012)
- [X] T030 Run `bash scripts/verify-no-em-dash.sh`, `dotnet format SoloDevVault.slnx --verify-no-changes`, `dotnet build SoloDevVault.slnx -c Release -warnaserror`, and `dotnet test SoloDevVault.slnx -c Release --no-build` per `quickstart.md` default checks
- [X] T031 [P] Walk through `specs/005-install-sv/quickstart.md` optional live install checklist manually when a finished release exists, including SC-003 (clone, `az login`, `sv run` after install) and SC-004 Windows paths where available; record gaps in `specs/005-install-sv/quickstart.md` only if steps diverge from scripts

---

## Dependencies & Execution Order

### Phase Dependencies

- **Phase 1**: No dependencies.
- **Phase 2**: Depends on Phase 1 for ADR and version baseline; **blocks** full story validation on real GitHub assets until T007 ships.
- **Phases 3–6**: Depend on Phase 2 (`SvEntry` and scripts). US1 tests need T005–T006; US2–US4 script tests need T008–T009 (T010–T011 parallel for Windows contract, not executed in default CI).
- **Phase 7**: After desired user stories complete.

### User Story Dependencies

| Story | Depends on | Notes |
| --- | --- | --- |
| US1 (P1) | Phase 2 T005–T006, T008–T011, T013–T015 | MVP: entry + docs; live install needs T007 release |
| US2 (P1) | US1 entry tests optional; needs T008–T009 fixtures | Can parallel with US1 docs after Phase 2 |
| US3 (P2) | T008, T020–T023 | Mostly docs + RID guards |
| US4 (P2) | T008–T009, T024–T028 | Fixture-heavy |

US1 and US2 can proceed in parallel after Phase 2 if different owners (tests vs docs).

### Within Each User Story

- `SvEntry` before `Program.cs` wiring (T005 then T006).
- Bash scripts before `InstallScriptTests.cs` fixtures that invoke them.
- Install script copies uninstall helper before removal fixture tests (T028 before T025 if testing full flow).

### Parallel Opportunities

- Phase 1: T003 and T004 in parallel with each other after T001–T002.
- Phase 2: T008, T009, T010, T011 in parallel after T005 (scripts do not need release workflow).
- Phase 3: T012 parallel with T013–T015 once T005–T006 exist.
- Phase 4–6: Many `[P]` test and doc tasks across files.

---

## Parallel Example: User Story 2

```bash
# After Phase 2 scripts exist, parallelise safety tests:
Task: T016 Add InstallScriptTests.cs base fixtures
Task: T019 Extend SvEntryTests.cs for 1.0.0+source line content

# Then sequential integration assertions:
Task: T017 Checksum failure preserves good sv
Task: T018 Transcript and app-dir safety
```

---

## Parallel Example: User Story 4

```bash
# Parallel fixture scenarios (different test methods/files):
Task: T024 Same version / no downgrade / preview replace
Task: T025 Offline uninstall and sibling sv preserved
# Then:
Task: T026 Interrupted removal
Task: T027 Removal documentation
```

---

## Implementation Strategy

### MVP First (User Story 1)

1. Complete Phase 1 and Phase 2 (minimum T005–T006, T008, T007 when ready to publish).
2. Complete Phase 3 (US1): T012–T015.
3. **STOP and VALIDATE**: `dotnet test`; optional live install per quickstart when a finished release exists.
4. Add US2 safety tests (Phase 4) before treating the slice as merge-ready.

### Incremental Delivery

1. Foundation → offline `SvEntry` and fixture install.
2. US1 → adopters can install and run `sv --version` / `sv run`.
3. US2 → default suite proves no secrets and clean failures.
4. US3 → multi-environment documentation and RID coverage.
5. US4 → upgrade/removal fixture coverage and removal docs.
6. Polish → full gates and optional live checklist.

### Parallel Team Strategy

- Developer A: T005–T006, T012, T019 (entry and tests).
- Developer B: T008–T011, T016–T018, T024–T026 (scripts and bash tests).
- Developer C: T001–T004, T007, T013–T015, T020, T027, T029 (ADR, release workflow, docs).

---

## Notes

- Do not add NuGet packages, `dotnet tool`, winget, or Dev Container features that install `sv` ([plan.md](plan.md)).
- PowerShell scripts implement the same contract as bash; default CI does not execute them ([research.md](research.md)).
- Public messages and docs: UK English; no em dash ([plan.md](plan.md) constraints).
- Receipt fields: only `product=solo-dev-vault` and `binary=<absolute path>` per `data-model.md` **Install receipt**.