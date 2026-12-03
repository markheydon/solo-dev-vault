#Requires -Version 5.1
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$Source = $null
switch ($args.Count) {
    0 { }
    2 {
        if ($args[0] -eq '-Source') {
            $Source = $args[1]
        } else {
            Write-Error 'This install script does not accept that option.'
            exit 1
        }
    }
    default {
        Write-Error 'This install script does not accept that option.'
        exit 1
    }
}

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$script:SourceFixtureDir = $null

function Remove-SourceFixtureDirectory {
    param([string]$Directory)

    if ($Directory -and (Test-Path -LiteralPath $Directory)) {
        Remove-Item -LiteralPath $Directory -Recurse -Force -ErrorAction SilentlyContinue
    }
}

function Get-HomeDirectory {
    if ($env:SV_INSTALL_HOME) {
        return $env:SV_INSTALL_HOME
    }
    return $env:USERPROFILE
}

function Get-SupportDirectory {
    Join-Path (Get-HomeDirectory) 'AppData\Local\SoloDevVault'
}

function Get-LegacySupportDirectory {
    Join-Path (Get-HomeDirectory) 'AppData\Local\SoloVault'
}

function Get-LegacyBinaryPath {
    Join-Path (Get-LegacySupportDirectory) 'sv.exe'
}

function Get-LegacyReceiptPath {
    Join-Path (Get-LegacySupportDirectory) 'install-receipt.txt'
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
        if ($line -eq 'product=solo-dev-vault') { return $true }
    }
    return $false
}

function Read-LegacyReceiptProduct {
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
        'product=solo-dev-vault'
        "binary=$Binary"
    ) | Set-Content -Path $ReceiptPath -Encoding UTF8
}

function Remove-LegacySupportFromUserPath {
    param([string]$LegacySupport)

    $userPath = [Environment]::GetEnvironmentVariable('Path', 'User')
    if ($userPath -like "*$LegacySupport*") {
        $parts = $userPath -split ';' | Where-Object { $_ -and $_ -ne $LegacySupport }
        [Environment]::SetEnvironmentVariable('Path', ($parts -join ';'), 'User')
    }
}

function Remove-LegacyWindowsInstallIfNeeded {
    param(
        [string]$ReceiptPath
    )

    if (Read-ReceiptProduct $ReceiptPath) {
        return
    }

    $legacyReceipt = Get-LegacyReceiptPath
    if (-not (Read-LegacyReceiptProduct $legacyReceipt)) {
        return
    }

    $legacyDest = Get-LegacyBinaryPath
    $legacyBinary = Read-ReceiptBinary $legacyReceipt
    if ($legacyBinary -ne $legacyDest) {
        return
    }

    if (Test-Path $legacyDest) {
        $removing = "$legacyDest.removing"
        if (Test-Path $removing) { Remove-Item -Force $removing }
        Move-Item -Force $legacyDest $removing
        Remove-Item -Force $removing
    }

    Remove-LegacySupportFromUserPath (Get-LegacySupportDirectory)

    $legacySupport = Get-LegacySupportDirectory
    $copiedUninstall = Join-Path $legacySupport 'Uninstall-Sv.ps1'
    Remove-Item -Force -ErrorAction SilentlyContinue $legacyReceipt, $copiedUninstall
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

function Resolve-SourceRepository {
    param([string]$Candidate)
    try {
        $resolved = (Resolve-Path -LiteralPath $Candidate -ErrorAction Stop).Path
    } catch {
        Write-Error 'The source path is not valid.'
        exit 1
    }

    $csproj = Join-Path $resolved 'src\SoloDevVault.Cli\SoloDevVault.Cli.csproj'
    if (-not (Test-Path -LiteralPath $csproj)) {
        Write-Error 'The source path is not valid.'
        exit 1
    }

    return $resolved
}

function Build-SourceFixture {
    param(
        [string]$RepoRoot,
        [string]$Rid,
        [string]$AssetName
    )

    $publishDir = Join-Path ([System.IO.Path]::GetTempPath()) ('sv-source-publish-' + [guid]::NewGuid().ToString('N'))
    $fixtureDir = Join-Path ([System.IO.Path]::GetTempPath()) ('sv-source-fixture-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $publishDir, $fixtureDir -Force | Out-Null

    try {
        if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
            Remove-SourceFixtureDirectory $fixtureDir
            Write-Error 'The source build failed.'
            exit 1
        }

        $csproj = Join-Path $RepoRoot 'src\SoloDevVault.Cli\SoloDevVault.Cli.csproj'
        $publishArgs = @(
            'publish', $csproj,
            '-c', 'Release',
            '-r', $Rid,
            '--self-contained', 'true',
            '-p:PublishSingleFile=true',
            '-p:IncludeNativeLibrariesForSelfExtract=true',
            '-p:DebugType=none',
            '-p:Version=0.0.1',
            '-p:InformationalVersion=0.0.1',
            '-p:IncludeSourceRevisionInInformationalVersion=false',
            '-o', $publishDir
        )

        & dotnet @publishArgs 2>&1 | Out-Null
        if ($LASTEXITCODE -ne 0) {
            Remove-SourceFixtureDirectory $fixtureDir
            Write-Error 'The source build failed.'
            exit 1
        }

        $published = Join-Path $publishDir 'sv.exe'
        if (-not (Test-Path -LiteralPath $published)) {
            Remove-SourceFixtureDirectory $fixtureDir
            Write-Error 'The source build failed.'
            exit 1
        }

        $assetPath = Join-Path $fixtureDir $AssetName
        Copy-Item -LiteralPath $published -Destination $assetPath -Force
        $hash = (Get-FileHash -Algorithm SHA256 -Path $assetPath).Hash.ToLowerInvariant()
        "$hash  $AssetName" | Set-Content -Path (Join-Path $fixtureDir 'SHA256SUMS') -Encoding UTF8 -NoNewline

        return [PSCustomObject]@{
            FixtureDir = $fixtureDir
            PublishDir = $publishDir
        }
    } catch {
        Remove-SourceFixtureDirectory $fixtureDir
        Write-Error 'The source build failed.'
        exit 1
    } finally {
        if (Test-Path -LiteralPath $publishDir) {
            Remove-Item -LiteralPath $publishDir -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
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
    param([string]$SourceRoot)

    if ($SourceRoot -and $env:SV_INSTALL_FIXTURE) {
        Write-Error 'The source and fixture options cannot be used together.'
        exit 1
    }

    $home = Get-HomeDirectory
    $rid = Resolve-RuntimeIdentifier
    $assetName = Get-AssetName $rid
    $dest = Get-BinaryPath
    $support = Get-SupportDirectory
    $receipt = Get-ReceiptPath
    $fixtureDir = $env:SV_INSTALL_FIXTURE

    Remove-LegacyWindowsInstallIfNeeded $receipt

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

    if ($SourceRoot) {
        $resolved = Resolve-SourceRepository $SourceRoot
        $built = Build-SourceFixture -RepoRoot $resolved -Rid $rid -AssetName $assetName
        $fixtureDir = $built.FixtureDir
        $script:SourceFixtureDir = $fixtureDir
    }

    if (-not (Test-Path $support)) { New-Item -ItemType Directory -Path $support -Force | Out-Null }
    $tmp = [System.IO.Path]::GetTempFileName()
    $sumsTmp = [System.IO.Path]::GetTempFileName()

    try {
        if ($fixtureDir) {
            Copy-Item (Join-Path $fixtureDir 'SHA256SUMS') $sumsTmp -Force
            Copy-Item (Join-Path $fixtureDir $assetName) $tmp -Force
        } else {
            $base = 'https://github.com/markheydon/solo-dev-vault/releases/latest/download'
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

try {
    Main -SourceRoot $Source
} finally {
    if ($script:SourceFixtureDir) {
        Remove-Item -LiteralPath $script:SourceFixtureDir -Recurse -Force -ErrorAction SilentlyContinue
        $script:SourceFixtureDir = $null
    }
}