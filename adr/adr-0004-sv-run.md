---
title: "ADR-0004: sv run command (R4)"
status: "Accepted"
date: "2026-12-02"
authors: "Solo Dev Vault maintainers"
tags: ["architecture", "cli", "r4"]
---

# ADR-0004: sv run command (R4)

**Status:** Accepted

## Context

Slice R4 must expose `sv run` as the workflow that joins an accepted `solo-vault.json` in the current directory, a required-secret read with the developer's Azure CLI sign-in, and a child process start with mapped environment assignments. The parent shell must stay unchanged. Secret values must not appear in Solo Dev Vault diagnostics. When the program starts, the process exit code is the program's status; when it does not start, the exit code is 1.

ADR-0001 deferred a console host boundary until this slice. The class library already holds R1, R2, and R3.

## Decision

- Add `src/SoloDevVault.Cli` with assembly name `sv`, referencing the existing `SoloDevVault` class library.
- Add `SoloDevVault.Run.RunCommand` in the library as the sole composer for `sv run`.
- `Program.cs` constructs `RepositoryManifestReader`, `RequiredSecretReader`, and `ChildProcessHost` with public constructors only, calls `RunCommand.ExecuteAsync` with `Console.Error`, and returns the integer without catching exceptions or registering cancel-key handlers.
- Invocation, manifest, secret, and child ordering follow [specs/004-sv-run/contracts/command.md](../specs/004-sv-run/contracts/command.md). Fixed failure sentences introduced by this command live in `RunMessages`; reused sentences come from existing outcome types only.
- Record the honest short-lived child-environment exposure in `docs/reference/sv-run.md`.
- Executable dispatch for `--version`, a bare invocation, and unknown commands is [ADR-0005](adr-0005-install-sv.md); `Program.cs` uses `SvEntry` before constructing Azure collaborators.

## Consequences

### Positive

- **POS-001**: Tests substitute the internal secret gateway and use real children on Linux CI without Azure.
- **POS-002**: One library assembly keeps composer logic next to the collaborators it orchestrates.
- **POS-003**: The executable name matches the product command developers type.

### Negative

- **NEG-001**: Fresh-machine PATH install remains slice R5; developers use `dotnet run --project src/SoloDevVault.Cli` until then.
- **NEG-002**: Only `run` is implemented; other verbs remain deferred.

## Alternatives Considered

### `Main` inside `SoloDevVault.csproj`

- **ALT-001**: **Description**: Ship the executable from the class library project.
- **ALT-002**: **Rejection Reason**: The product executable name is `sv`, and the test project should not reference an executable host.

### System.CommandLine or another parser package

- **ALT-003**: **Description**: Parse verbs and future options with a packaged CLI framework.
- **ALT-004**: **Rejection Reason**: This slice accepts no options, and the constitution does not allow a new package without explicit approval.

### Composer in the console project only

- **ALT-005**: **Description**: Keep orchestration in `Program.cs` so the library stays free of command knowledge.
- **ALT-006**: **Rejection Reason**: Tests must call the composer with the internal secret gateway; placing it in the library preserves the existing `InternalsVisibleTo` boundary.

## Implementation Notes

- **IMP-001**: Production types live under `src/SoloDevVault/Run/` and `src/SoloDevVault.Cli/`; tests under `tests/SoloDevVault.Tests/Run/`.
- **IMP-002**: `RunCommand` does not call `Environment.SetEnvironmentVariable`, does not catch generic `Exception`, and does not cancel vault reads.