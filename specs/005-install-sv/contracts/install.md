# Contract: Install and removal

Layout and messages for [data-model.md](../data-model.md). Assets are [release-assets.md](release-assets.md).

The published steps are the ones in `docs/tutorial/getting-started.md` and `docs/how-to/install-sv.md`. They do not tell the developer to edit a shell startup file, clone Solo Dev Vault, or take administrator rights. They say that success is a new terminal.

## Scripts

| Environment | Install | Removal |
| --- | --- | --- |
| Linux, including WSL, a Dev Container, and a Codespace | `scripts/install-sv.sh` | `scripts/uninstall-sv.sh`, copied into the support directory at install |
| Windows | `scripts/Install-Sv.ps1` | `scripts/Uninstall-Sv.ps1`, copied into the support directory at install |

The published install steps save the script and then run that file. They do not pipe the download straight into a shell. The published removal steps run the copied script when it exists. When it does not, they print `sv was not installed.` and exit 0. Removal does not download.

Fixture variables are not part of the published steps. When `SV_INSTALL_FIXTURE` is set, the shell script reads assets from that directory, uses `SV_INSTALL_HOME` as the home directory, uses `SV_INSTALL_RID` when it is set, and does not open a network connection. The PowerShell script honours the same variable names. Unset, both scripts use the GitHub latest-download URLs and the real home directory.

Source mode is not part of the published steps. When the bash script is invoked with exactly two words, `--source` and a repository root path, or when the PowerShell script receives `-Source` with a repository root path, the script builds a self-contained `sv` from that clone with finished identity `0.0.1`, writes a temporary fixture directory and checksum file, and follows the same install order from step 6 without contacting GitHub. The publish command sets `Version` and `InformationalVersion` to `0.0.1` and `IncludeSourceRevisionInInformationalVersion` to `false` so the identity is not suffixed with source control metadata. Source mode requires `dotnet` on `PATH`. The repository root must contain `src/SoloDevVault.Cli/SoloDevVault.Cli.csproj`. Source mode and `SV_INSTALL_FIXTURE` cannot be used together.

## Messages

Each message is one line. None of them include a secret value, a token, a vault name, or a secret name.

| Situation | Exit | Text |
| --- | --- | --- |
| Arguments are not exactly zero words, or not exactly `--source` plus one path (bash), or PowerShell received other parameters besides optional `-Source` | 1 | `This install script does not accept that option.` |
| Source path does not resolve or lacks `src/SoloDevVault.Cli/SoloDevVault.Cli.csproj` | 1 | `The source path is not valid.` |
| Source mode and `SV_INSTALL_FIXTURE` are both set | 1 | `The source and fixture options cannot be used together.` |
| Source mode and `dotnet` is missing or publish fails | 1 | `The source build failed.` |
| Release URL fails, asset is missing, processor is not one of the four identifiers, or the verified file’s identity is not a finished `MAJOR.MINOR.PATCH` | 1 | `The release cannot be obtained.` |
| Checksum file missing, no line for this asset, or digest mismatch | 1 | `The release cannot be obtained. The checksum check failed.` |
| Destination exists without a Solo Dev Vault receipt, or another `sv` would still be found first after the PATH rule | 1 | `The name sv is already taken.` |
| Linux destination directory is not on `PATH` | 1 | `sv cannot be started by name.` |
| Install placed the candidate, or the receipt already has that same identity | 0 | `Installed sv <identity>. Open a new terminal to start sv.` |
| Receipt is a newer finished identity than the candidate | 0 | `sv <identity> is already installed.` |
| Removal deleted this install | 0 | `sv was removed.` |
| Removal found no receipt, or the copied uninstall script is absent | 0 | `sv was not installed.` |

`<identity>` is the finished `MAJOR.MINOR.PATCH` the command reports, without the `sv ` prefix.

A failure leaves the previous destination bytes in place when they existed. It does not write a receipt for the failed candidate.

## Legacy migration

Run after the runtime identifier and home directory are known, and before the PATH and receipt checks in **Install order** steps 2 through 5. Use no network.

| Environment | Legacy support directory | Legacy receipt `product` | Legacy fixed binary |
| --- | --- | --- | --- |
| Linux | `$HOME/.local/share/solo-vault/` | `solo-vault` | `$HOME/.local/bin/sv` |
| Windows | `%LOCALAPPDATA%\SoloVault\` | `solo-vault` | `%LOCALAPPDATA%\SoloVault\sv.exe` |

When the new support directory has no valid receipt and the legacy row above matches:

- **Linux**: If the Linux fixed binary exists and the legacy receipt’s `binary=` equals that path, write the new receipt under `solo-dev-vault`, copy the current uninstall script there, and delete legacy support files only. Do not remove the binary.
- **Windows**: If the legacy receipt’s `binary=` equals the legacy fixed binary, follow the published removal order for that legacy tree only (rename-delete `sv.exe`, remove the legacy directory from the user `Path`, delete the legacy receipt and copied uninstall), then continue install into `SoloDevVault`.

Skip migration when the new receipt already has `product=solo-dev-vault`. Copied uninstall scripts under legacy folders from `v1.0.0` keep recognising `product=solo-vault` until the developer removes them or repeats install.

## Install order

1. Resolve the runtime identifier from the machine, or from `SV_INSTALL_RID` in fixture mode.
1a. Run [Legacy migration](#legacy-migration) when it applies.
2. On Linux, if `$HOME/.local/bin` is not on `PATH`, print `sv cannot be started by name.` and stop.
3. On Windows, read the user and system `Path` as a new process would see them after prepending `%LOCALAPPDATA%\SoloDevVault`.
4. If the fixed destination exists and `install-receipt.txt` is missing or its `product` is not `solo-dev-vault`, print `The name sv is already taken.` and stop.
5. If some other `sv` would still be the one a new terminal starts, print `The name sv is already taken.` and stop.
6. Obtain `SHA256SUMS` and the asset: download from GitHub when neither fixture nor source mode applies; read from `SV_INSTALL_FIXTURE` in fixture mode; build from the source repository in source mode, then read from the temporary fixture directory. Copy the asset to a temporary file in the destination directory. The temporary name is not `sv` or `sv.exe`.
7. Verify the digest. On failure, delete the temporary file and print the checksum sentence.
8. Run the temporary file with `--version`. If the line is not `sv` plus a finished `MAJOR.MINOR.PATCH`, delete the temporary file and print `The release cannot be obtained.`
9. If the receipt already records that finished identity, or records a greater finished identity, delete the temporary file and print the matching success sentence. Do not rename.
10. Rename the temporary file onto the destination. On Linux, mark it executable. This is the install commit point.
11. Write the receipt, copy the uninstall script into the support directory, and on Windows prepend the support directory to the user `Path` if it is not already there.
12. Print the installed sentence.

Until step 10, a previous good destination still starts. The script does not call `az`, `git`, or `dotnet`. It does not read the current directory’s files.

## Removal order

1. If the copied script is what the published steps run, and the receipt is missing, print `sv was not installed.` and stop. Do not search `PATH` for another `sv`.
2. If the receipt’s binary path is not the fixed destination, stop without deleting and print `sv was not installed.`
3. If the destination exists, rename it to a sibling `sv.removing` or `sv.exe.removing`, then delete that sibling. This rename is the removal commit point.
4. Delete the receipt and the copied uninstall script’s support files that this install wrote, except a sibling that step 3 has not yet deleted. On Windows, remove the support directory from the user `Path` only after step 3.
5. Print `sv was removed.`

Before step 3, the previous binary still starts. The script does not open a network connection. An interrupt during step 3 leaves either the original name or a file that is not named `sv`. It does not leave a shorter file at the original name. It does not delete a Solo Dev Vault source checkout.

## Repeat and offline

Repeating install for the same finished release takes the success path in step 9. Repeating it when the newest finished release is newer takes step 10. A preview or draft identity on the receipt takes step 10 when the candidate is finished.

Removal uses only local files. It has the same result with or without a network connection.
