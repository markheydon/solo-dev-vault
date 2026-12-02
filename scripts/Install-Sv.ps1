#Requires -Version 5.1
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path

function Get-HomeDirectory {
    if ($env:SV_INSTALL_HOME) {
        return $env:SV_INSTALL_HOME
    }
    return $env:USERPROFILE
}

function Get-SupportDirectory {
    Join-Path (Get-HomeDirectory) 'AppData\Local\SoloVault'
}

function Get-BinaryPath {
    Join-Path (Get-SupportDirectory) 'sv.exe'
}

function Get-ReceiptPath {
    Join-Path (Get-SupportDirectory) 'install-receipt.txt'
}

function Resolve-RuntimeIdentifier {
    if ($env:SV_INSTALL_RID) {
        return $env:SV_INSTALL_RID
    }

    $arch = $env:PROCESSOR_ARCHITECTURE
    if ($arch -eq 'ARM64' -or $arch -eq 'aarch64') {
        return 'win-arm64'
    }
    if ($arch -eq 'AMD64' -or $arch -eq 'x86') {
        return 'win-x64'
    }

    Write-Error 'The release cannot be obtained.'
    exit 1
}

function Get-AssetName {
    param([string]$Rid)
    switch ($Rid) {
        'win-x64' { return 'sv-win-x64.exe' }
        'win-arm64' { return 'sv-win-arm64.exe' }
        'linux-x64' { return 'sv-linux-x64' }
        'linux-arm64' { return 'sv-linux-arm64' }
        default {
            Write-Error 'The release cannot be obtained.'
            exit 1
        }
    }
}

function Test-FinishedIdentity {
    param([string]$Identity)
    return $Identity -match '^\d+\.\d+\.\d+$'
}

function Compare-FinishedIdentities {
    param([string]$Left, [string]$Right)
    $l = $Left.Split('.')
    $r = $Right.Split('.')
    for ($i = 0; $i -lt 3; $i++) {
        $lv = [int]$l[$i]
        $rv = [int]$r[$i]
        if ($lv -gt $rv) { return 'greater' }
        if ($lv -lt $rv) { return 'less' }
    }
    return 'equal'
}

function Get-IdentityFromBinary {
    param([string]$Binary)
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $Binary
    $psi.ArgumentList.Add('--version')
    $psi.RedirectStandardOutput = $true
    $psi.UseShellExecute = $false
    $p = [System.Diagnostics.Process]::Start($psi)
    $line = $p.StandardOutput.ReadLine()
    $p.WaitForExit()
    if ($line -and $line.StartsWith('sv ')) {
        return $line.Substring(3)
    }
    return ''
}

function Read-ReceiptProduct {
    param([string]$ReceiptPath)
    if (-not (Test-Path $ReceiptPath)) { return $false }
    foreach ($line in Get-Content $ReceiptPath) {
        if ($line -eq 'product=solo-vault') { return $true }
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

function Write-Receipt {
    param([string]$ReceiptPath, [string]$Binary)
    $dir = Split-Path -Parent $ReceiptPath
    if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
    @(
        'product=solo-vault'
        "binary=$Binary"
    ) | Set-Content -Path $ReceiptPath -Encoding UTF8
}

function Test-Checksum {
    param([string]$SumsFile, [string]$AssetName, [string]$FilePath)
    if (-not (Test-Path $SumsFile)) { return $false }
    $expected = $null
    foreach ($line in Get-Content $SumsFile) {
        if ($line.EndsWith("  $AssetName")) {
            $expected = ($line -split '  ')[0]
            break
        }
    }
    if (-not $expected) { return $false }
    $actual = (Get-FileHash -Algorithm SHA256 -Path $FilePath).Hash.ToLowerInvariant()
    return $actual -eq $expected
}

function Test-SvWouldStartFirst {
    param([string]$Dest, [string]$SearchPath)
    foreach ($part in ($SearchPath -split ';')) {
        if ([string]::IsNullOrWhiteSpace($part)) { continue }
        $candidate = Join-Path $part 'sv.exe'
        if (Test-Path $candidate) {
            return [PSCustomObject]@{
                Found   = $candidate
                IsOurs  = ($candidate -ieq $Dest)
            }
        }
    }

    return [PSCustomObject]@{ Found = $null; IsOurs = $true }
}

function Main {
    $home = Get-HomeDirectory
    $rid = Resolve-RuntimeIdentifier
    $assetName = Get-AssetName $rid
    $dest = Get-BinaryPath
    $support = Get-SupportDirectory
    $receipt = Get-ReceiptPath

    $userPath = [Environment]::GetEnvironmentVariable('Path', 'User')
    $machinePath = [Environment]::GetEnvironmentVariable('Path', 'Machine')
    $effectiveUserPath = if ($userPath -like "*$support*") { $userPath } else { "$support;$userPath" }
    $searchPath = if ($machinePath) { "$machinePath;$effectiveUserPath" } else { $effectiveUserPath }
    $first = Test-SvWouldStartFirst $dest $searchPath
    if (-not $first.IsOurs) {
        Write-Error 'The name sv is already taken.'
        exit 1
    }

    if ((Test-Path $dest) -and -not (Read-ReceiptProduct $receipt)) {
        Write-Error 'The name sv is already taken.'
        exit 1
    }

    if (-not (Test-Path $support)) { New-Item -ItemType Directory -Path $support -Force | Out-Null }
    $tmp = [System.IO.Path]::GetTempFileName()
    $sumsTmp = [System.IO.Path]::GetTempFileName()

    try {
        if ($env:SV_INSTALL_FIXTURE) {
            Copy-Item (Join-Path $env:SV_INSTALL_FIXTURE 'SHA256SUMS') $sumsTmp -Force
            Copy-Item (Join-Path $env:SV_INSTALL_FIXTURE $assetName) $tmp -Force
        } else {
            $base = 'https://github.com/markheydon/solo-vault/releases/latest/download'
            Invoke-WebRequest -Uri "$base/SHA256SUMS" -OutFile $sumsTmp
            Invoke-WebRequest -Uri "$base/$assetName" -OutFile $tmp
        }
    } catch {
        Remove-Item -Force -ErrorAction SilentlyContinue $tmp, $sumsTmp
        Write-Error 'The release cannot be obtained.'
        exit 1
    }

    if (-not (Test-Checksum $sumsTmp $assetName $tmp)) {
        Remove-Item -Force $tmp, $sumsTmp
        Write-Error 'The release cannot be obtained. The checksum check failed.'
        exit 1
    }

    $identity = Get-IdentityFromBinary $tmp
    if (-not (Test-FinishedIdentity $identity)) {
        Remove-Item -Force $tmp, $sumsTmp
        Write-Error 'The release cannot be obtained.'
        exit 1
    }

    if ((Test-Path $dest) -and (Read-ReceiptProduct $receipt)) {
        $installed = Get-IdentityFromBinary $dest
        if ($installed -and (Test-FinishedIdentity $installed)) {
            $cmp = Compare-FinishedIdentities $installed $identity
            if ($cmp -eq 'equal') {
                Remove-Item -Force $tmp, $sumsTmp
                Write-Output "Installed sv $identity. Open a new terminal to start sv."
                exit 0
            }
            if ($cmp -eq 'greater') {
                Remove-Item -Force $tmp, $sumsTmp
                Write-Output "sv $installed is already installed."
                exit 0
            }
        }
    }

    Move-Item -Force $tmp $dest
    Remove-Item -Force $sumsTmp

    Write-Receipt $receipt $dest
    Copy-Item (Join-Path $ScriptDir 'Uninstall-Sv.ps1') (Join-Path $support 'Uninstall-Sv.ps1') -Force

    $currentUserPath = [Environment]::GetEnvironmentVariable('Path', 'User')
    if ($currentUserPath -notlike "*$support*") {
        [Environment]::SetEnvironmentVariable('Path', "$support;$currentUserPath", 'User')
    }

    Write-Output "Installed sv $identity. Open a new terminal to start sv."
    exit 0
}

Main