# Implementation Plan: Install `sv`

**Branch**: `005-install-sv` | **Date**: 2026-12-02 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/005-install-sv/spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

Slice R5 makes `sv` startable by name on a fresh Windows, WSL, Dev Container, or Codespace machine, without a Solo Dev Vault clone, administrator rights, or a hand-edited shell startup file. Publish four self-contained single-file builds (Windows and Linux, each for 64-bit Intel/AMD and 64-bit Arm) on the existing GitHub Release for a `v*.*.*` tag, with one `SHA256SUMS` asset. Published install steps download the newest finished release only, verify the checksum, and place `sv` for the current user. Removal is a local script planted at install time, so it works with no network and deletes only that install.

The executable gains `sv --version`, a bare-invocation hint, and an unknown-command refusal. `sv run` stays the R4 composer. No new NuGet package.

## Technical Context

**Language/Version**: C# on .NET 10 (`net10.0`, SDK band in `global.json`) for the CLI. Install and removal are a bash script and a Windows PowerShell 5.1 script. Release publishing uses the existing .NET SDK on GitHub Actions.

**Primary Dependencies**: The existing `SoloDevVault` library and `src/SoloDevVault.Cli`. GitHub Releases on `markheydon/solo-dev-vault` for the finished release and its checksum file. No new NuGet package. Linux steps use `curl` and `sha256sum`, which ship on Ubuntu WSL, the .NET Dev Container image, and GitHub Codespaces. Windows steps use `Invoke-WebRequest` and `Get-FileHash` in Windows PowerShell.

**Storage**: One user-local install per environment. Linux binary `$HOME/.local/bin/sv` and support files under `$HOME/.local/share/solo-dev-vault/`. Windows binary and support files under `%LOCALAPPDATA%\SoloDevVault\`. A receipt file records that this product owns that binary. No repository files, no vault, no secret store. Install migrates legacy `solo-vault` / `SoloVault` state from the `v1.0.0` paths per [contracts/install.md](contracts/install.md) **Legacy migration**.

**Testing**: xUnit v3 with Microsoft.Testing.Platform and built-in `Assert`. Entry-point tests call a library type and do not sign in to Azure. Bash install and removal tests use a local fixture directory and do not contact GitHub or Key Vault. The PowerShell scripts implement the same contract; the default suite does not require a Windows runner.

**Target Platform**: Windows and Linux, each on 64-bit Intel/AMD (`win-x64`, `linux-x64`) and 64-bit Arm (`win-arm64`, `linux-arm64`). WSL, a Dev Container, and a Codespace use the Linux build for that processor. The installed command does not need the .NET SDK or the shared .NET runtime. 32-bit and macOS are out of this slice.

**Project Type**: Existing class library plus console host, plus release assets and adopter docs. The console remains `Main` plus a thin entry type. Install is not a `dotnet tool` and not a package-manager package.

**Performance Goals**: A developer who follows only the published install steps can run `sv --version` in a new terminal within 10 minutes on a normal network (SC-001). The default suite does not download a GitHub release and does not encode a latency benchmark.

**Constraints**: Install, release check, bare `sv`, unknown command, and removal do not read or write a secret, do not contact a vault, and do not change an application repository. A failed install or a checksum mismatch does not replace a good `sv`. Removal does not leave a truncated binary and does not delete another program named `sv`. UK English. No em dash. Warnings are errors. Public members need XML documentation. The default suite passes without Azure credentials or network access to Key Vault.

**Scale/Scope**: One current user in one environment. Four runtime identifiers. One finished release at a time. Per-repository auto-install, Codespaces prebuilds, NuGet, winget, and installing the .NET SDK, Azure CLI, or git are out of this slice.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

### Pre-research

| Gate | Result | Evidence |
| --- | --- | --- |
| I. Secrets safety | Pass | This slice does not read secrets. New commands and scripts must not print a vault name, a secret name, a token, or a secret value. `sv run` remains the only path that contacts a vault, and it keeps the R4 child-only exposure. |
| II. Azure Key Vault and Entra | Pass | Install and removal do not authenticate. No client secret is introduced. `sv run` still uses the existing `AzureCliCredential` path. |
| III. Tests without live Azure | Pass | Version, bare, and unknown-command tests are local. Install tests use a fixture directory. A live GitHub download is optional and is not the default suite. |
| IV. Scope and architecture | Pass | Work is roadmap R5. It distributes the R4 command and adds the entry points the spec requires. An ADR records the release layout and the user-local install. No package, no package catalogue, and no change to manifest, secret, or child rules. |
| V. Engineering quality gates | Pass | `net10.0`, warnings as errors, XML docs, UK English, and the existing format, build, and test gates. The release workflow grows publish and upload steps for this slice. The pull-request CI jobs stay as they are. |

### Post-design

Re-checked after `research.md`, `data-model.md`, `contracts/`, and `quickstart.md`. The design publishes self-contained single-file binaries, verifies `SHA256SUMS` before any rename onto `sv`, and keeps removal on a script already stored in the user profile. `SvEntry` handles version, bare invocation, and unknown commands before `RunCommand`. Tests stay offline. Getting started carries the install steps and still describes clone, sign-in, and `sv run`. The contributor source guide remains, labelled for contributors. No gate failed. No entry in Complexity Tracking.

No package is added. Azure packages remain the ones R2 already pinned.

## Project Structure

### Documentation (this feature)

```text
specs/005-install-sv/
├── plan.md              # This file
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/           # Phase 1
│   ├── command.md
│   ├── install.md
│   └── release-assets.md
├── checklists/
│   └── requirements.md
└── tasks.md             # Phase 2 (/speckit-tasks)
```

### Source Code (repository root)

```text
src/SoloDevVault/
└── Run/
    ├── RunCommand.cs           # existing sv run composer
    └── SvEntry.cs              # version, bare, unknown, then run

src/SoloDevVault.Cli/
├── SoloDevVault.Cli.csproj        # InformationalVersion 1.0.0+source unless publish overrides it
└── Program.cs                  # calls SvEntry; constructs RunCommand only for sv run

scripts/
├── install-sv.sh
├── uninstall-sv.sh
├── Install-Sv.ps1
└── Uninstall-Sv.ps1

tests/SoloDevVault.Tests/
├── Run/
│   ├── SvEntryTests.cs
│   └── InstallScriptTests.cs   # bash fixtures; skip when bash is absent
└── Run/RunCommandTests.cs      # existing composer tests stay

.github/workflows/release.yml   # publish four RIDs, SHA256SUMS, upload to the tag release
docs/tutorial/getting-started.md
docs/how-to/install-sv.md
CONTRIBUTING.md                 # contributor source run and install smoke tests (not on public site)
docs/reference/sv-run.md        # executable rows for non-run words move to this slice
adr/adr-0005-install-sv.md
plan/RELEASE.md
VERSIONING.md
```

**Structure Decision**: Keep the class library and the `sv` console project from R4. Put dispatch in `SvEntry` so tests can supply a release identity and a run delegate without launching Azure. Keep `RunCommand` as the `sv run` composer and do not retarget its existing unknown-command tests; the executable no longer uses that sentence for a bare or unknown invocation. Put install and removal in `scripts/`, matching the existing shell and PowerShell split. Extend `.github/workflows/release.yml` so a finished tag carries the four binaries and `SHA256SUMS`. With the implementing change, add `adr/adr-0005-install-sv.md` (Accepted) and an amendment line on ADR-0004 stating that executable dispatch for `--version`, a bare invocation, and unknown commands is ADR-0005. Update the ADR index. Update adopter docs so getting started contains the install steps and does not tell an adopter to clone Solo Dev Vault in order to obtain `sv`. Keep contributor source-run steps in [CONTRIBUTING.md](../../CONTRIBUTING.md) and state that they are for contributors.

## Complexity Tracking

No constitution violations require justification.

## Implementation notes for `/speckit-tasks`

- Public behaviour is fixed by [contracts/command.md](contracts/command.md), [contracts/install.md](contracts/install.md), and [contracts/release-assets.md](contracts/release-assets.md).
- `Program.cs` reads `AssemblyInformationalVersion` and calls `SvEntry`. It passes `CancellationToken.None`. It does not catch exceptions. It constructs `RunCommand` only when the first word is exactly `run`.
- `sv run` diagnostics, exit codes, and secret handling stay as in [specs/004-sv-run/contracts/command.md](../004-sv-run/contracts/command.md). Do not open a manifest for `--version`, a bare invocation, or an unknown command.
- Publish properties (`PublishSingleFile`, `SelfContained`, `IncludeNativeLibrariesForSelfExtract`, `InformationalVersion`) belong on the release workflow command, not on everyday `dotnet build`.
- The install commit point is an atomic rename of a checksum-verified file onto the destination. Until that rename, the previous `sv` stays in place. A checksum failure deletes only the temporary file.
- The removal commit point is an atomic rename of the installed binary aside, then delete of that renamed file. Do not truncate the destination in place. Do not edit PATH before that rename. Do not delete a path that the receipt does not own.
- Do not append to shell startup files. Linux uses `$HOME/.local/bin`, which a new terminal on the supported Linux environments already searches. Windows prepends `%LOCALAPPDATA%\SoloDevVault` to the user `Path` environment variable.
- Fixture environment variables in the scripts are for tests. The published steps do not set them and do not mention them.
- Do not add a NuGet package, a `dotnet tool` manifest, winget, or a Dev Container feature that installs `sv`.
- Out of scope: per-repository auto-install, Codespaces prebuilds, macOS, 32-bit, installing the .NET SDK, Azure CLI, or git, and any change to secret-read or child-process rules.
