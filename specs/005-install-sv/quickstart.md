# Quickstart: Install `sv`

Validation for [contracts/command.md](contracts/command.md), [contracts/install.md](contracts/install.md), and [contracts/release-assets.md](contracts/release-assets.md). The default commands do not sign in to Azure and do not download a GitHub release.

## Prerequisites

- .NET 10 SDK, as pinned in `global.json`, for the default suite and for contributor `dotnet run`.
- `bash` and `sha256sum` for the install fixture tests. Linux CI and the Dev Container provide them. The facts skip when `bash` is absent.
- `dotnet` on `PATH` for the optional install `--source` fact in the default suite. That fact skips when `dotnet` is absent. Fixture-only install facts do not need `dotnet`.
- Repository root as the working directory.
- No `az login`, no Key Vault, and no finished GitHub Release for the default checks.

A published install uses the steps in `docs/tutorial/getting-started.md`. Those steps need a network and a finished release. They are the optional check below, not `dotnet test`.

## Default checks

Run the suite:

```bash
dotnet test SoloDevVault.slnx -c Release
```

The new tests must pass with no network to Key Vault and no network to GitHub. They cover:

1. No words prints `Solo Dev Vault. Use sv run or sv --version.` on the error stream, returns 1, and does not call the run delegate.
2. `--version` alone prints `sv ` plus the supplied identity on standard output, returns 0, and does not call the run delegate.
3. `--version` with another word, `--help`, and `doctor` each print `That command is not part of this install.` and return 1, without calling the run delegate.
4. A first word `run` calls the run delegate with the original words and returns that delegate’s code. The entry writes nothing of its own.
5. A local informational version of `1.0.0+source` is what `sv --version` prints for an unreleased build. The line does not contain a vault name or a secret name.
6. On Linux, when `$HOME/.local/bin` is not on `PATH`, the bash install script prints `sv cannot be started by name.`, returns 1, and does not download or create `sv`.
7. With `SV_INSTALL_FIXTURE` pointing at a directory that holds a fake `sv-linux-x64` (or the identifier under test) and a matching `SHA256SUMS`, the bash install script places `sv` under the fixture home, writes a receipt whose product is `solo-dev-vault`, copies the uninstall script, and prints the installed sentence. It does not need `dotnet`, `az`, or `git` on `PATH`.
8. A digest mismatch and a missing checksum line each print `The release cannot be obtained. The checksum check failed.`, return 1, and leave an existing good `sv` byte-for-byte.
9. A missing asset prints `The release cannot be obtained.`, returns 1, and does not create `sv`.
10. A destination file with no receipt prints `The name sv is already taken.`, returns 1, and leaves that file.
11. When another `sv` on `PATH` would still start before the fixed destination (including a Windows system `Path` entry ahead of the user install path), the install script prints `The name sv is already taken.`, returns 1, and does not change the destination file.
12. When the receipt identity equals the candidate, the script succeeds and does not change the file. When the receipt identity is a greater finished version, the script prints `sv <identity> is already installed.` and does not change the file. When the receipt identity is a preview, the script replaces it with the finished candidate.
13. The copied uninstall script, run with the network tools removed from `PATH`, prints `sv was removed.` and a new lookup no longer finds that binary. A second run prints `sv was not installed.` A different `sv` outside the install path is still present.
14. Stopping the uninstall script before the rename leaves the previous `sv` runnable. The fixture test invokes the script in a mode that returns before the rename, and then runs the installed file.
15. Install and removal transcripts for the cases above do not contain a sentinel vault name or secret name, and they do not create files in a sample application directory.
16. Unknown bash install arguments, including `--help`, print `This install script does not accept that option.` and return 1.
17. Bash install with an invalid `--source` path prints `The source path is not valid.` and returns 1.
18. Bash install with `--source` and `SV_INSTALL_FIXTURE` set prints `The source and fixture options cannot be used together.` and returns 1.
19. When `dotnet` is on `PATH`, bash install with `--source` pointing at this repository root builds and places `sv` with identity `0.0.1`, writes a receipt whose product is `solo-dev-vault`, copies the uninstall script, and prints the installed sentence. It does not contact GitHub. Skip when `dotnet` is absent.

Existing `RunCommand` tests stay. A bare `RunCommand` invocation can still print `The command is sv run.` That sentence is not the executable’s bare-invocation line.

`docs/tutorial/getting-started.md` links to install steps, then clone, `az login`, and `sv run`. It does not tell an adopter to clone Solo Dev Vault in order to obtain `sv`. Contributor source runs live in [CONTRIBUTING.md](../../CONTRIBUTING.md) (Validate `sv` as a contributor).

## Optional source install (contributors)

Item 19 in the default suite already exercises bash `--source` install from this clone when `dotnet` is present. Use this section for manual checks that the suite does not cover: a new terminal, Windows `Install-Sv.ps1 -Source`, and full removal.

1. From the clone, run `./scripts/install-sv.sh --source` with the repository root path (or `Install-Sv.ps1 -Source` on Windows). The script prints `Installed sv 0.0.1` and does not contact GitHub.
2. Open a new terminal. `sv --version` prints `sv 0.0.1`.
3. Follow the published removal steps. A new terminal no longer starts that install.

## Optional live install

This check is not part of `dotnet test`. It needs a finished GitHub Release that already has the four assets and `SHA256SUMS`. Do not point it at a preview tag.

1. On a machine where `sv` is not already the published install, follow only the published steps for that operating system. Open a new terminal and run `sv --version`. It prints `sv` and the finished identity and exits 0.
2. Repeat with no `dotnet`, `az`, or `git` on `PATH`. `sv --version` still succeeds.
3. Run the published steps again. The new terminal still prints that identity.
4. Break the checksum locally only in a fixture copy, or skip this live mutation. The default suite already covers a mismatched digest.
5. Follow the published removal steps with the network disconnected. When that install was the only `sv`, a new terminal cannot start `sv`. Run removal again. It prints `sv was not installed.`
6. On a second environment that was not installed (Windows versus WSL, or the other processor), `sv` does not start from the first install.

A Dev Container rebuild, and a Codespace created without a prebuild, do not contain `sv` until the steps are run there again.
