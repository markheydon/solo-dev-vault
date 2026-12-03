# Research: Install `sv`

Decisions for [spec.md](spec.md). The slice distributes the existing `sv` executable. It does not change manifest parsing, secret reads, or child-process rules.

## Runtime that works with no .NET SDK

**Decision:** Publish `src/SoloDevVault.Cli` as a self-contained single-file executable for `linux-x64`, `linux-arm64`, `win-x64`, and `win-arm64`. Set `PublishSingleFile`, `SelfContained`, and `IncludeNativeLibrariesForSelfExtract` on the release `dotnet publish` command only. Ship the one executable per identifier, not the `.pdb` and not the intermediate publish folder. Leave everyday `dotnet build` and `dotnet test` framework-dependent.

**Rationale:** `sv --version` must succeed when the .NET SDK is not installed, including on 64-bit Arm Windows and Linux. Microsoft’s publish docs state that `PublishSingleFile` implies a self-contained app unless self-contained is turned off, and that a self-contained app does not need a preinstalled runtime. Including native libraries in the file keeps one checksummed asset. The supported machines already provide the OS libraries .NET uses there (Windows, Ubuntu WSL, the .NET Dev Container image, Codespaces), so this slice does not vendor OpenSSL or ICU and does not switch on invariant globalization. Keeping single-file properties off the project file avoids slowing and warning on contributor builds.

**Alternatives considered:**

- Framework-dependent publish, or `dotnet tool install`. Rejected. Both need a .NET runtime or SDK, and the spec says install and `sv --version` succeed when the SDK is absent.
- Native AOT. Rejected. The Azure Identity and Key Vault client libraries are reflection-heavy. AOT would be a second publish mode and a trimming risk for `sv run`, which this slice must not regress. Self-contained single-file is enough.
- One portable binary for every processor. Rejected. Single-file apps are runtime-identifier specific. The spec treats Intel/AMD and Arm as separate installs.

## Where the finished release is published

**Decision:** Keep tag-triggered GitHub Releases in `.github/workflows/release.yml`. A tag `v*.*.*` with no hyphenated letter suffix stays a finished release, as the workflow already sets `prerelease` when the tag matches `-[a-zA-Z]`. The workflow also publishes the four binaries and one `SHA256SUMS` file and uploads them to that release. Install resolves the asset with `https://github.com/markheydon/solo-dev-vault/releases/latest/download/<asset>`. That URL follows GitHub’s latest release, which the REST docs define as the most recent non-prerelease, non-draft release. There is no version argument.

**Rationale:** The repository already creates the GitHub Release on `v*.*.*` and records in [VERSIONING.md](../../VERSIONING.md) that R5 would define distribution. `releases/latest` matches the spec’s current release: newest finished, drafts and previews ignored. A 404 or a missing asset is “the release cannot be obtained”. Using the download URL avoids a JSON parser and a dependency on `jq`. The existing release job runs on `ubuntu-latest`; the .NET SDK can publish the Windows and Linux identifiers from that runner, so this slice does not add a Windows publish job.

**Alternatives considered:**

- NuGet, `dotnet tool`, winget, apt, or a Codespaces prebuild. Rejected. The spec allows one published method, says a missing extra tool is not a requirement, and defers prebuilds and per-repository auto-install. A tool package would also require the SDK.
- Choosing an older tag, a draft, or a prerelease from the script. Rejected. The spec forbids offering those and forbids putting an older finished release back.
- Calling the GitHub API and parsing JSON in bash. Rejected. The latest-download URL is the same selection rule with fewer moving parts.

## Checksum before the binary becomes `sv`

**Decision:** `SHA256SUMS` is GNU `sha256sum` text: lowercase hex, two spaces, then the asset file name. The install script downloads the checksum file and the asset for the machine’s identifier into a temporary file in the destination directory, verifies the hash, and only then renames that file onto `sv` or `sv.exe`. A missing checksum file, a missing line for that asset, or a mismatch exits non-zero, prints `The release cannot be obtained. The checksum check failed.`, and deletes the temporary file. It does not rename. Network failure, HTTP failure, and an unknown processor print `The release cannot be obtained.` and do not rename.

**Rationale:** The spec requires a published checksum, treats a missing or mismatched checksum as a release that cannot be obtained, and requires that phrase “checksum check failed”. It also requires that a failed attempt leave any previous good install as the one a new terminal starts. An atomic rename on the same volume is the commit point. Verifying before executing the downloaded file avoids running an unchecked binary. PowerShell `Get-FileHash -Algorithm SHA256` and Linux `sha256sum` compute the same digest.

**Alternatives considered:**

- Authenticode or a signed apt repository. Rejected. Those are further catalogues and extra trust tools. The spec asks for a published checksum.
- Checksum after copying over the existing `sv`. Rejected. A failed check would already have replaced the good binary.

## Install location, PATH, and a name that is already taken

**Decision:** Linux installs `$HOME/.local/bin/sv` and writes support files under `$HOME/.local/share/solo-dev-vault/`. The script does not edit `.bashrc`, `.profile`, or any other shell startup file. If `$HOME/.local/bin` is not already on `PATH`, install fails without writing `sv`. Windows installs `%LOCALAPPDATA%\SoloDevVault\sv.exe` and prepends that directory to the user `Path` environment variable with `[Environment]::SetEnvironmentVariable`. That is not a shell startup file and does not need administrator rights. A new terminal is the proof, and the script says so. System `Path` is searched before the user `Path`. If a system directory already contains `sv.exe`, Windows install fails and does not write the file. **Amendment (2026-12-03):** `v1.0.0` used `solo-vault` / `SoloVault`; install now migrates that layout once per [contracts/install.md](contracts/install.md) **Legacy migration**.

If the destination file exists and there is no Solo Dev Vault receipt, install fails with `The name sv is already taken.` and does not overwrite it. If another `sv` would still be found before the destination after the PATH rule above, install fails with the same sentence and does not write. WSL and Windows are different homes and different PATH lists, so an install in one does not satisfy the other. A Dev Container rebuild creates a new container filesystem; this slice does not add a named volume for the install.

**Rationale:** The spec requires `sv` by name, no administrator rights, and no hand-edited startup file. This Dev Container’s `PATH` already includes `$HOME/.local/bin` ahead of `/usr/bin`. Ubuntu’s default profile and Codespaces do the same for a new login terminal. Windows has no equivalent user bin on `PATH` until the user environment is updated; a new process then sees it without editing a profile. Refusing to overwrite a file we do not own keeps removal’s promise that another program named `sv`, including a source checkout, stays in place. Prepending the user directory is what makes a later directory lose, which is how a successful install becomes the `sv` a new terminal starts.

**Alternatives considered:**

- `/usr/local/bin` or Program Files. Rejected. Those need administrator rights on a normal machine.
- Appending a line to `.bashrc` from the script. Rejected. The spec says the developer does not hand-edit startup files, and removal would have to undo that edit without breaking the rest of the file. The supported Linux environments already search `$HOME/.local/bin`.
- `setx`. Rejected. It can truncate `Path` at 1024 characters. The .NET user-environment API does not.

## Newest finished release, previews, and no downgrade

**Decision:** The candidate is whatever `releases/latest/download` returns after the checksum passes. The script runs that temporary file with `--version`. The identity must be `sv` plus a finished `MAJOR.MINOR.PATCH` with no hyphen. Otherwise the script deletes the temporary file and reports that the release cannot be obtained. If the receipt’s binary is already that same identity, the script deletes the temporary file, leaves the binary, and exits 0. If the receipt’s binary is a finished identity with a higher `MAJOR.MINOR.PATCH`, the script does the same and does not replace it. If the receipt’s binary is older, or its identity is a preview, a draft, or any other non-finished text, the script renames the temporary file onto the destination. Comparison is numeric per component. There is no channel flag and no tag argument.

**Rationale:** GitHub’s latest release is the newest finished release by GitHub’s rule, so the script cannot ask for a preview, a draft, or an older tag. Running `--version` on the verified file binds the identity to the bytes just checked. The explicit greater-than check covers a machine that already has a newer finished install if GitHub’s “latest” pointer is an older finished release. The spec says a preview or a draft that this install starts is replaced by the newest finished release, even when the finished number is lower. Same-release repeat succeeds and keeps reporting that release.

**Alternatives considered:**

- Semver that treats a preview as newer because its number is higher. Rejected. The spec replaces a preview or a draft with the newest finished release.
- Always overwrite with latest, including when latest is older. Rejected. The spec forbids putting an older finished release back.

## Removal with no network

**Decision:** Install copies `uninstall-sv.sh` or `Uninstall-Sv.ps1` into the support directory while it still has a network. Published removal runs that local file. If the file is absent, the published steps print `sv was not installed.` and exit 0. The script itself, when the receipt is absent, prints the same sentence and deletes nothing. When the receipt’s `product` is `solo-dev-vault`, removal renames only the fixed destination (`$HOME/.local/bin/sv` or `%LOCALAPPDATA%\SoloDevVault\sv.exe`) to a sibling `*.removing` and then deletes that sibling. It then removes the receipt and, on Windows, removes that directory from the user `Path`. It does not follow a path written in the receipt if that path is not the fixed destination. It does not download, and it does not look for another `sv`.

**Rationale:** Removal must succeed offline both when the install is present and when it is already absent. A script fetched at removal time would need a network. The rename is the commit point: before it, the previous binary still starts; after it, the name `sv` is gone and the leftover file is not named `sv`, so a new terminal does not start a truncated program. Deleting only the fixed path we own leaves a source checkout or another `sv` elsewhere on `PATH`.

**Alternatives considered:**

- `curl` the uninstall script at removal time. Rejected. The spec requires removal with no network.
- `rm` of every `sv` on `PATH`. Rejected. The spec removes only this published install.
- Truncating or overwriting the binary with an empty file. Rejected. An interrupt can leave a file that is still named `sv` and does not run.

## What “no extra tool” means

**Decision:** The published Windows steps are Windows PowerShell, which is part of supported Windows. The published Linux steps are `bash`, `curl`, and `sha256sum`, which are part of the supported Linux environments (Ubuntu WSL, `mcr.microsoft.com/devcontainers/dotnet`, and GitHub Codespaces). The steps do not install or require the .NET SDK, Azure CLI, git, winget, Homebrew, or a package the developer adds for Solo Dev Vault. A machine that cannot open HTTPS at all is outside the scenarios this slice tests. The scripts do not call `az` or `git` and do not read the application repository.

**Rationale:** The clarification says a normal shell and a network connection are enough, and that a missing .NET SDK, Azure CLI, or git does not fail install. Those three are the tools the epic uses later for `sv run dotnet run`, clone, and sign-in. A pure-bash TLS client cannot verify GitHub’s certificate or follow the release redirect safely. `curl` on these Linux environments is how the shell reaches the network. It is not a second install method.

**Alternatives considered:**

- Document `apt-get install curl` first. Rejected. That is an extra tool the spec says is not required, and it can need administrator rights.
- PowerShell on Linux. Rejected. Fresh WSL and a fresh Codespace do not include `pwsh`.

## Executable entry

**Decision:** Add `SoloDevVault.Run.SvEntry`. `Program.cs` calls it with the assembly informational version. No words prints `Solo Dev Vault. Use sv run or sv --version.` to the error stream and returns 1. Exactly `--version` prints `sv <informational version>` to the standard output and returns 0. Any other first word except `run` prints `That command is not part of this install.` and returns 1. The first word `run` calls `RunCommand` with the same arguments as today. Local builds set informational version `1.0.0+source`. The release workflow overrides it with the tag without the leading `v` (`1.2.3` or `1.2.3-preview.1`). None of these branches construct the manifest reader, the secret reader, or the child host.

**Rationale:** The spec adds three executable outcomes that R4 folded into `The command is sv run.` Keeping that sentence inside `RunCommand` preserves the composer tests and the R4 contract for a direct caller. The product executable must not use it for a bare invocation or an unknown command, and `--version` must not look like a failed `run`. A library type lets tests pass a version string and a run delegate with no Azure and no GitHub.

**Alternatives considered:**

- Change `RunMessages.UnknownCommand` and the R4 tests. Rejected. That sentence remains the composer’s guard. The executable contract is the new one, and the reference page for `sv run` is updated so the executable rows match `SvEntry`.
- `System.CommandLine`. Rejected. No new package, and the spec has three fixed shapes.

## Tests and docs

**Decision:** Extend `tests/SoloDevVault.Tests` with `SvEntry` tests and bash fixture tests. Fixture mode is `SV_INSTALL_FIXTURE` (a directory of assets and `SHA256SUMS`), `SV_INSTALL_HOME`, and `SV_INSTALL_RID`. When the fixture is set, the shell script must not open a network connection. Tests cover checksum mismatch, missing checksum, name taken, same-version repeat, no downgrade, preview replaced by finished, removal offline, removal when absent, and an interrupted removal that has not yet renamed. They assert a sentinel vault-like string never appears. Skip the bash facts when `bash` is not on `PATH`. The PowerShell scripts follow [contracts/install.md](contracts/install.md) and are not executed on the Ubuntu CI runner. Adopter steps live in `docs/tutorial/getting-started.md` and `docs/how-to/install-sv.md`. Contributor source runs live in `CONTRIBUTING.md` and are labelled for contributors only.

**Rationale:** Constitution III requires the default suite to pass without Key Vault. A fixture directory is the offline stand-in for a GitHub release. CI is `ubuntu-latest`, so the bash script is the executed proof of the install state machine. The Windows script is the same contract for the other shell. A live download needs a finished release that may not exist until the first tag after this slice, so it stays optional in the quickstart.

**Alternatives considered:**

- Hitting `api.github.com` from `dotnet test`. Rejected. It is not Key Vault, but it is flaky, rate-limited, and fails before the first finished release exists.
- A Windows GitHub-hosted runner added only to execute `Install-Sv.ps1`. Rejected for this slice. It would change pull-request CI for a script that mirrors the bash contract. The quickstart records a manual Windows pass when a Windows machine is available.
