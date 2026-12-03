#Requires -Version 5.1
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Get-HomeDirectory {
    if ($env:SV_INSTALL_HOME) {
        return $env:SV_INSTALL_HOME
    }
    return $env:USERPROFILE
}

function Get-SupportDirectory {
    Join-Path (Get-HomeDirectory) 'AppData\Local\SoloDevVault'
}

function Get-BinaryPath {
    Join-Path (Get-SupportDirectory) 'sv.exe'
}

function Get-ReceiptPath {
    Join-Path (Get-SupportDirectory) 'install-receipt.txt'
}

function Read-ReceiptProduct {
    param([string]$ReceiptPath)
    if (-not (Test-Path $ReceiptPath)) { return $false }
    foreach ($line in Get-Content $ReceiptPath) {
        if ($line -eq 'product=solo-dev-vault') { return $true }
    }
    return $false
}

function Read-ReceiptBinary {
    param([string]$ReceiptPath)
    foreach ($line in Get-Content $ReceiptPath) {
        if ($line.StartsWith('binary=')) { return $line.Substring(7) }
    }
    return $null
}

function Main {
    $support = Get-SupportDirectory
    $receipt = Get-ReceiptPath
    $fixedDest = Get-BinaryPath
    $copied = Join-Path $support 'Uninstall-Sv.ps1'

    if (-not (Test-Path $copied)) {
        Write-Output 'sv was not installed.'
        exit 0
    }

    if (-not (Read-ReceiptProduct $receipt)) {
        Write-Output 'sv was not installed.'
        exit 0
    }

    $receiptBinary = Read-ReceiptBinary $receipt
    if ($receiptBinary -ne $fixedDest) {
        Write-Output 'sv was not installed.'
        exit 0
    }

    if ($env:SV_UNINSTALL_STOP_BEFORE_RENAME -and $env:SV_INSTALL_FIXTURE) {
        exit 0
    }

    if (Test-Path $fixedDest) {
        $removing = "$fixedDest.removing"
        if (Test-Path $removing) { Remove-Item -Force $removing }
        Move-Item -Force $fixedDest $removing
        Remove-Item -Force $removing
    }

    Remove-Item -Force -ErrorAction SilentlyContinue $receipt
    Remove-Item -Force -ErrorAction SilentlyContinue $copied

    $userPath = [Environment]::GetEnvironmentVariable('Path', 'User')
    if ($userPath -like "*$support*") {
        $parts = $userPath -split ';' | Where-Object { $_ -and $_ -ne $support }
        [Environment]::SetEnvironmentVariable('Path', ($parts -join ';'), 'User')
    }

    Write-Output 'sv was removed.'
    exit 0
}

Main