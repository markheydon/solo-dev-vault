---
title: Install sv
parent: How-to
nav_order: 2
---

# Install `sv`

Published steps install the newest **finished** GitHub Release for your machine. They do not clone Solo Dev Vault, need administrator rights, or edit shell startup files by hand. Success is judged in a **new terminal** (the terminal open during install may not see `sv` yet).

Default CI runs bash install fixtures only. The Windows PowerShell scripts follow the same contract; parity is validated manually where a Windows host is available until optional Windows automation exists.

## Separate environments

Install once per environment. Each combination needs its own install:

| Environment | Script | Binary |
| --- | --- | --- |
| Windows (64-bit Intel/AMD) | `Install-Sv.ps1` | `%LOCALAPPDATA%\SoloDevVault\sv.exe` |
| Windows (64-bit Arm) | `Install-Sv.ps1` | same path (Arm build) |
| WSL, Dev Container, or Codespace (64-bit Intel/AMD) | `install-sv.sh` | `$HOME/.local/bin/sv` |
| WSL, Dev Container, or Codespace (64-bit Arm) | `install-sv.sh` | same path (Arm build) |

Windows and WSL do not share an install. A 64-bit Intel/AMD install does not satisfy 64-bit Arm, and the other way around. Opening a repository, starting a Dev Container, or creating a Codespace does **not** install `sv` by itself.

On supported Linux targets, a new terminal is assumed to include `$HOME/.local/bin` on `PATH`. When it does not, install fails with `sv cannot be started by name.`

## Linux install (bash)

1. Save the install script from this repository:

   ```bash
   curl -fsSL -o install-sv.sh \
     https://raw.githubusercontent.com/markheydon/solo-dev-vault/main/scripts/install-sv.sh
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
   Invoke-WebRequest -Uri "https://raw.githubusercontent.com/markheydon/solo-dev-vault/main/scripts/Install-Sv.ps1" -OutFile Install-Sv.ps1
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

If you installed `sv` from **`v1.0.0`**, support files lived under `solo-vault` or `SoloVault`. Re-running install from `main` migrates that layout automatically to `solo-dev-vault` or `SoloDevVault`. When migration cannot run, use the old uninstall path once (`~/.local/share/solo-vault/uninstall-sv.sh` or `%LOCALAPPDATA%\SoloVault\Uninstall-Sv.ps1`), then install again.

## Removal (offline)

Removal uses the uninstall script copied into your profile at install time. It does not need a network connection.

### Linux

```bash
~/.local/share/solo-dev-vault/uninstall-sv.sh
```

### Windows

```powershell
& "$env:LOCALAPPDATA\SoloDevVault\Uninstall-Sv.ps1"
```

Open a new terminal to confirm `sv` no longer starts from this install. Another program named `sv` elsewhere may still start; removal deletes only this published install.