---
title: "ADR-0005: Install sv (R5)"
status: "Accepted"
date: "2026-12-02"
authors: "Solo Dev Vault maintainers"
tags: ["architecture", "cli", "distribution", "r5"]
---

# ADR-0005: Install `sv` (R5)

**Status:** Accepted

## Context

Slice R5 must make `sv` startable by name on a fresh Windows, WSL, Dev Container, or Codespace machine without a Solo Dev Vault source checkout, administrator rights, or a hand-edited shell startup file. The executable must answer `sv --version`, refuse bare and unknown invocations, and keep `sv run` as the R4 composer. Finished releases carry four self-contained single-file builds and one `SHA256SUMS` file on the existing GitHub Release workflow.

ADR-0004 placed orchestration in `RunCommand` and used one unknown sentence for non-`run` invocations at the composer. The product executable needs distinct entry behaviour before Azure types are constructed.

## Decision

- Publish `src/SoloDevVault.Cli` as self-contained single-file hosts for `linux-x64`, `linux-arm64`, `win-x64`, and `win-arm64` from `.github/workflows/release.yml` only.
- Add `SoloDevVault.Run.SvEntry` for bare invocation, `--version`, unknown commands, and delegation to `RunCommand` when the first word is `run`.
- `Program.cs` reads the assembly informational version, calls `SvEntry`, and constructs manifest, secret, and child types only when the run delegate runs.
- Provide bash and Windows PowerShell install and removal scripts under `scripts/`, user-local paths per `specs/005-install-sv/data-model.md`, checksum verification before rename onto `sv`, and offline removal via a script copied at install.
- Record release asset names and adopter install steps in repository documentation; contributor `dotnet run` builds use informational version `1.0.0+source`. Install source mode (`--source` or `-Source`) publishes `0.0.1` without GitHub, per `specs/005-install-sv/data-model.md`.

## Consequences

### Positive

- **POS-001**: Entry tests run without Azure or GitHub; bash fixtures mirror the install state machine offline.
- **POS-002**: Release binaries run with no .NET SDK for `sv --version`.
- **POS-003**: R4 `RunCommand` contract and tests stay unchanged behind the run delegate.

### Negative

- **NEG-001**: Four publishes per tag extend the release workflow duration.
- **NEG-002**: Default CI executes bash install tests only; Windows script parity relies on manual or adopter verification until optional automation exists.

## Alternatives Considered

### `dotnet tool` or NuGet package

- **ALT-001**: **Description**: Distribute `sv` as a tool package.
- **ALT-002**: **Rejection Reason**: Requires a .NET SDK or runtime on the machine, which the spec excludes for install success.

### Change `RunCommand` unknown text for all callers

- **ALT-003**: **Description**: Reuse one sentence for bare `sv` at the executable and composer.
- **ALT-004**: **Rejection Reason**: The executable contract names Solo Dev Vault and `sv run`; the composer keeps the R4 guard for direct callers.

## Implementation Notes

- **IMP-001**: Executable dispatch for `--version`, bare invocation, and unknown commands is this ADR; `sv run` dispatch remains ADR-0004.
- **IMP-002**: Receipt files contain only `product=solo-dev-vault` and `binary=<absolute path>`; identity comparisons run the installed binary with `--version`.
- **IMP-003**: `1.0.0+source` is for unreleased `dotnet run` binaries. `0.0.1` from install source mode is a finished identity for contributor PATH installs only; GitHub release assets use the tag version.
- **IMP-004**: Support directories are `solo-dev-vault` (Linux) and `SoloDevVault` (Windows). Install scripts migrate one-time from `solo-vault` / `SoloVault` receipts shipped with `v1.0.0` before PATH and receipt checks; new uninstall copies recognise `product=solo-dev-vault` only.