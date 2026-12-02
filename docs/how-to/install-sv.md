---
title: Install sv
parent: How-to
nav_order: 2
---

# Install `sv`

Published steps install the newest **finished** GitHub Release for your machine. They do not clone Solo Vault, need administrator rights, or edit shell startup files by hand. Success is judged in a **new terminal** (the terminal open during install may not see `sv` yet).

Default CI runs bash install fixtures only. The Windows PowerShell scripts follow the same contract; parity is validated manually where a Windows host is available until optional Windows automation exists.

## Separate environments

Install once per environment. Each combination needs its own install:

| Environment | Script | Binary |
| --- | --- | --- |
| Windows (64-bit Intel/AMD) | `Install-Sv.ps1` | `%LOCALAPPDATA%\SoloVault\sv.exe` |
| Windows (64-bit Arm) | `Install-Sv.ps1` | same path (Arm build) |
| WSL, Dev Container, or Codespace (64-bit Intel/AMD) | `install-sv.sh` | `$HOME/.local/bin/sv` |
| WSL, Dev Container, or Codespace (64-bit Arm) | `install-sv.sh` | same path (Arm build) |

Windows and WSL do not share an install. A 64-bit Intel/AMD install does not satisfy 64-bit Arm, and the other way around. Opening a repository, starting a Dev Container, or creating a Codespace does **not** install `sv` by itself.

On supported Linux targets, a new terminal is assumed to include `$HOME/.local/bin` on `PATH`. When it does not, install fails with `sv cannot be started by name.`

## Linux install (bash)

1. Save the install script from this repository:

   ```bash
   curl -fsSL -o install-sv.sh \
     https://raw.githubusercontent.com/markheydon/solo-vault/main/scripts/install-sv.sh
   chmod +x install-sv.sh
   ```

2. Run the saved file (not a pipe into the shell):

   ```bash
   ./install-sv.sh
   ```

3. Open a **new terminal** and run:

   ```bash
   sv --version
   ```

## Windows install (PowerShell)

1. Save the install script from this repository in Windows PowerShell:

   ```powershell
   Invoke-WebRequest -Uri "https://raw.githubusercontent.com/markheydon/solo-vault/main/scripts/Install-Sv.ps1" -OutFile Install-Sv.ps1
   ```

2. Run the saved file:

   ```powershell
   .\Install-Sv.ps1
   ```

3. Open a **new terminal** and run:

   ```powershell
   sv --version
   ```

## Upgrade

Repeat the install steps for your environment. The script always selects the newest finished release. It does not install previews or drafts, and it does not put an older finished release back when a newer one is already installed.

## Removal (offline)

Removal uses the uninstall script copied into your profile at install time. It does not need a network connection.

### Linux

```bash
~/.local/share/solo-vault/uninstall-sv.sh
```

### Windows

```powershell
& "$env:LOCALAPPDATA\SoloVault\Uninstall-Sv.ps1"
```

Open a new terminal to confirm `sv` no longer starts from this install. Another program named `sv` elsewhere may still start; removal deletes only this published install.

## Install from a clone (contributors)

**Contributors and pre-merge smoke tests only.** Adopters should use the [published steps](#linux-install-bash) above (`releases/latest`). This path is not part of the adopter workflow in [Getting started](../tutorial/getting-started.md).

Use it when you have a Solo Vault clone on disk, the .NET SDK from [`global.json`](https://github.com/markheydon/solo-vault/blob/main/global.json), and you want `sv` on your `PATH` from a local build (for example to exercise install, `sv --version`, uninstall, and `sv run` before merge).

The script builds a self-contained `sv` from the clone, reports identity **`0.0.1`**, and does not download from GitHub. A later published install replaces it when a newer finished release is available.

### Linux (bash)

From anywhere, with the repository root path:

```bash
./scripts/install-sv.sh --source /path/to/solo-vault
```

When your current directory is already the clone:

```bash
./scripts/install-sv.sh --source .
```

### Windows (PowerShell)

```powershell
.\scripts\Install-Sv.ps1 -Source C:\path\to\solo-vault
```

### After install

Open a **new terminal** and run:

```bash
sv --version
```

Expect `sv 0.0.1`. To remove this install, use the [removal](#removal-offline) steps above.

To invoke `sv run` once without installing, see [Run `sv` from source](run-sv-from-source.md) (`dotnet run`).

## Contributors

To run from a source checkout without installing to `PATH`, see [Run `sv` from source](run-sv-from-source.md) (contributors only).