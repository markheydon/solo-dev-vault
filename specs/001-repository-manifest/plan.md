# Implementation Plan: Repository Manifest

**Branch**: `001-repository-manifest` | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/001-repository-manifest/spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

Slice R1 accepts or rejects a committed `solo-vault.json` at a repository root. The file names one Azure Key Vault and maps environment variable names to Key Vault secret names. It never holds secret values, and checking it never contacts Azure.

Implement that contract in the existing `SoloDevVault` class library. Read at most the root file `solo-vault.json`. A missing file is absence, not a failure. Supplied content is checked for size, UTF-8, a single JSON object, the two allowed properties, and the naming rules in the spec. Rejections return a fixed diagnostic that states the rule and the location, and that diagnostic does not contain the rejected text. An accepted result preserves the vault name and the mappings as written, in file order.

## Technical Context

**Language/Version**: C# on .NET 10 (`net10.0`, SDK band in `global.json`)

**Primary Dependencies**: Shared framework only. `System.Text.Json.Utf8JsonReader` parses the object. No new NuGet package.

**Storage**: The manifest is the git file `solo-vault.json`. The library holds an accepted model in memory and does not write a second copy.

**Testing**: xUnit v3 with Microsoft.Testing.Platform and built-in `Assert`. No mocks and no Azure.

**Target Platform**: `net10.0` class library. Later slices host it in the `sv` CLI on Windows and Linux. This slice does not add a CLI.

**Project Type**: Library inside the current single production project.

**Performance Goals**: One repository file, at most 64 KiB, checked locally in well under a second. No network and no throughput target.

**Constraints**: Names only. Diagnostics must not echo rejected text or file contents. No Azure calls, no shell changes, no secret values in exceptions, logs, or test output. UK English. No em dash. Warnings are errors. Public members need XML documentation. Do not add NuGet packages.

**Scale/Scope**: One vault and one environment map per file. Typical maps are small; the hard cap is the 64 KiB file limit. Profiles, tags, CLI discovery during `sv run`, and secret reads are out of this slice.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

### Pre-research

| Gate | Result | Evidence |
| --- | --- | --- |
| I. Secrets safety | Pass | The spec forbids secret values in the file and in diagnostics. This slice does not display values. |
| II. Azure Key Vault and Entra | Pass | No authentication and no data-plane read. No client secret is introduced. |
| III. Tests without live Azure | Pass | The check is a pure function of bytes plus a local file read. The default suite does not need credentials. |
| IV. Scope and architecture | Pass | Work stays on roadmap R1. One existing project. No new layer. The new public parser types are recorded in an ADR with the implementing change, as the constitution requires for a public API. |
| V. Engineering quality gates | Pass | `net10.0`, warnings as errors, XML docs, UK English, and the existing format, build, and test gates. |

### Post-design

Re-checked after `research.md`, `data-model.md`, `contracts/`, and `quickstart.md`. The design still uses the shared framework, one project, no network, and result values instead of exception text. No gate failed. No entry in Complexity Tracking.

## Project Structure

### Documentation (this feature)

```text
specs/001-repository-manifest/
├── plan.md              # This file
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/           # Phase 1
│   ├── repository-manifest.md
│   ├── diagnostics.md
│   └── library.md
├── checklists/
│   └── requirements.md
└── tasks.md             # Phase 2 (/speckit-tasks)
```

### Source Code (repository root)

```text
src/SoloDevVault/
├── Manifest/
│   ├── EnvironmentMapping.cs
│   ├── RepositoryManifest.cs
│   ├── ManifestEnums.cs
│   ├── ManifestDiagnostic.cs
│   ├── ManifestOutcome.cs
│   ├── ManifestDiagnosticMessages.cs
│   ├── ManifestNameValidator.cs
│   ├── ManifestAscii.cs
│   ├── RepositoryManifestReader.cs
│   ├── ManifestJsonParser.cs (internal)
│   └── ManifestDiagnosticFactory.cs (internal)
└── SoloDevVault.csproj

tests/SoloDevVault.Tests/
└── Manifest/
    ├── RepositoryManifestReaderTests.cs
    ├── RepositoryManifestReaderRejectionTests.cs
    ├── RepositoryManifestReaderReadTests.cs
    └── RepositoryManifestReaderShapeTests.cs

adr/adr-0001-repository-manifest.md
docs/reference/repository-manifest.md
```

**Structure Decision**: Keep the scaffold project `src/SoloDevVault` and the existing test project. Add a `Manifest` folder for the reader, the accepted model, and the diagnostic. Split tests by concern (accept, file rejection, `ReadAsync`, shape/case) so MTP filters stay clear; see `tasks.md`. Do not add a CLI project, a Core/Azure split, or an interface with one implementation. Remove `Placeholder` and its test once a real public type exists. With the implementing change, add `adr/adr-0001-repository-manifest.md` (Accepted) describing this in-process parser and the absence of an Azure dependency, and update the ADR index. Update `docs/reference/repository-manifest.md` so the published reference matches the spec instead of the earlier "schema TBD" illustration. `docs/index.md` and `docs/reference/index.md` should drop the "schema TBD" wording in the same change.

## Complexity Tracking

No constitution violations require justification.

## Implementation notes for `/speckit-tasks`

- Public surface and rules are fixed by [contracts/library.md](contracts/library.md), [contracts/repository-manifest.md](contracts/repository-manifest.md), and [contracts/diagnostics.md](contracts/diagnostics.md). Do not invent a second schema.
- Validation failures return `ManifestOutcome.Rejected`. They do not throw. `OperationCanceledException` from `ReadAsync` still propagates.
- Parser exceptions are caught at the reader boundary. Their `Message` is never copied into a diagnostic, log, or rethrown exception.
- A missing root file is `Absent`. Empty, unreadable, oversized, and non-UTF-8 content is `Rejected`.
- Tests live in `tests/SoloDevVault.Tests` and follow `Method_State_Expected`. Assert the vault name, mapping order, rule, location, and that the diagnostic text does not contain a sentinel from the rejected input.
- Out of scope: `sv` commands, walking parent directories, Azure SDK calls, profiles, tags, and writing secrets anywhere.
