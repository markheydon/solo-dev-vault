# Data Model: Install `sv`

Entities for [spec.md](spec.md). Command text is [contracts/command.md](contracts/command.md). Install and removal rules are [contracts/install.md](contracts/install.md). Release files are [contracts/release-assets.md](contracts/release-assets.md).

This slice does not add a manifest field, a secret record, or a child-process field.

## Supported environment

One install target. An install in one target does not create the command in another.

| Field | Type | Rules |
| --- | --- | --- |
| Operating system | `windows` or `linux` | WSL, a Dev Container, and a Codespace are `linux`. |
| Processor | `x64` or `arm64` | 64-bit Intel/AMD is `x64`. 64-bit Arm is `arm64`. 32-bit is not a supported value. |
| Runtime identifier | string | `win-x64`, `win-arm64`, `linux-x64`, or `linux-arm64`, from the two fields above. |

The published script selects the identifier from the machine it is running on. It does not accept an identifier argument in the published steps.

## Release identity

The human-readable text `sv --version` prints, without a secret, a vault name, or a secret name.

| Form | Meaning |
| --- | --- |
| `sv MAJOR.MINOR.PATCH` | A finished release. `MAJOR`, `MINOR`, and `PATCH` are decimal integers with no extra suffix. |
| `sv MAJOR.MINOR.PATCH-preview…` or any identity containing `-draft` | A preview or a draft. The published install does not select these. If this install is what a new terminal starts, repeating the install replaces them with the newest finished release. |
| `sv 1.0.0+source` | A contributor `dotnet run` build from source. It is not a finished release. Removal of the published install does not delete this build. |
| `sv 0.0.1` from source install | A finished identity produced only by install source mode (`--source` or `-Source`). It is not a GitHub Release asset. A newer finished release from GitHub replaces it when the published steps succeed. |

The executable prints the informational version it was built with, prefixed by `sv `.

## Current release

The newest finished GitHub Release for `markheydon/solo-dev-vault`. Drafts and prereleases are not the current release. The install script has no parameter that selects a tag.

| Rule | Effect |
| --- | --- |
| No finished release, or the asset for this environment is missing | Install fails. The previous install, if any, stays. |
| Candidate identity is not finished `MAJOR.MINOR.PATCH` | Install fails after the checksum check. The previous install stays. |
| No receipt yet | Install places the candidate. |
| Receipt identity equals the candidate | Install succeeds and leaves that binary. |
| Receipt identity is finished and greater than the candidate | Install succeeds and leaves the newer binary. |
| Receipt identity is an older finished release, a preview, a draft, or any other text | Install replaces the binary with the candidate. |

Ordering compares `MAJOR`, then `MINOR`, then `PATCH`, as integers. A hyphenated identity is not greater than a finished identity.

## Release asset

One file attached to a GitHub Release. It is not a repository file.

| Asset | Rule |
| --- | --- |
| `sv-linux-x64` | Self-contained single-file Linux Intel/AMD executable. |
| `sv-linux-arm64` | Self-contained single-file Linux Arm executable. |
| `sv-win-x64.exe` | Self-contained single-file Windows Intel/AMD executable. |
| `sv-win-arm64.exe` | Self-contained single-file Windows Arm executable. |
| `SHA256SUMS` | One lowercase SHA-256 line per asset above. Two spaces between the digest and the file name. |

The installed command is named `sv` or `sv.exe`, not the asset file name.

## Installed command

The `sv` a new terminal starts after a successful install in that environment.

| Field | Linux | Windows |
| --- | --- | --- |
| Binary | `$HOME/.local/bin/sv` | `%LOCALAPPDATA%\SoloDevVault\sv.exe` |
| Support directory | `$HOME/.local/share/solo-dev-vault/` | `%LOCALAPPDATA%\SoloDevVault\` |
| PATH | The binary’s directory is already on `PATH` in a new terminal. The script does not edit shell startup files. | The script prepends the support directory to the user `Path`. A new process sees it. |

The binary is not a path into a Solo Dev Vault source checkout. Opening a repository, starting a Dev Container, or creating a Codespace does not create this entity. A container rebuild drops it because it lives on the container filesystem, not in a named volume and not in the application repository.

## Install receipt

A UTF-8 text file in the support directory, named `install-receipt.txt`. It contains no secret, token, vault name, or secret name.

| Line | Rule |
| --- | --- |
| `product=solo-dev-vault` | Required. Removal ignores a receipt without this line. |
| `binary=<absolute path>` | The fixed destination for this operating system. Removal deletes the binary only when this path is that fixed destination. |

The receipt is written only after the binary rename succeeds. A failed install does not write a new receipt over a good one.

## Published steps

Adopter-facing text in the getting-started tutorial and the install how-to.

| Step set | Needs network | Needs a hand-edited startup file | Needs administrator rights |
| --- | --- | --- | --- |
| Install or repeat install | Yes | No | No |
| Removal | No | No | No |

The .NET SDK is named only for the later `sv run dotnet run` example. Azure CLI and git are named only for the later clone and sign-in sequence. Their absence is not an install failure.

## State transitions

| From | Event | To |
| --- | --- | --- |
| Absent | Checksum-verified finished release, destination free, name available | Installed at that identity |
| Installed | Same finished identity again | Installed, same file |
| Installed, older finished, preview, or draft | Newer selection rule in [Current release](#current-release) says replace | Installed at the candidate identity |
| Installed, newer finished | Candidate is an older finished release | Installed, unchanged |
| Absent or installed | Release cannot be obtained, checksum failure, or name taken | Unchanged |
| Installed | Removal reaches the rename commit point | Absent. Another `sv` elsewhere may still start |
| Installed | Removal stops before the rename | Installed, same file |
| Absent | Removal | Absent, with `sv was not installed.` |

The install commit point is the rename of the temporary file onto the destination. The removal commit point is the rename of the destination to a sibling whose name is not `sv`.
