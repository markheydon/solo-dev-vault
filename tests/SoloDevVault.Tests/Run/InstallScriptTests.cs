using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace SoloDevVault.Tests.Run;

public sealed class InstallScriptTests
{
    private const string VaultSentinel = "mark-dev-secrets";
    private const string SecretSentinel = "freeagent-sandbox-client-secret";
    private const string LegacySupportSegment = "solo-vault";
    private const string SupportSegment = "solo-dev-vault";
    private const string ProductLine = "product=solo-dev-vault";
    private const string LegacyProductLine = "product=solo-vault";

    private static readonly CancellationToken CancellationToken = TestContext.Current.CancellationToken;

    private static readonly string? BashPath = FindBash();
    private static readonly string RepoRoot = FindRepoRoot();
    private static readonly string InstallScript = Path.Combine(RepoRoot, "scripts", "install-sv.sh");
    private static readonly string UninstallScriptSource = Path.Combine(RepoRoot, "scripts", "uninstall-sv.sh");

    [Fact]
    public async Task Install_WhenLocalBinMissingFromPath_FailsWithCannotStartByName()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var fixture = CreateFixture("1.0.0", "linux-x64");

        var (exit, _, stderr) = await RunInstallAsync(
            home,
            fixture,
            path: "/usr/bin:/bin",
            rid: "linux-x64");

        Assert.Equal(1, exit);
        Assert.Equal("sv cannot be started by name.", stderr.Trim());
    }

    [Fact]
    public async Task Install_UnknownArgument_FailsWithFixedMessage()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var (exit, _, stderr) = await RunInstallScriptAsync(home, ["--help"]);

        Assert.Equal(1, exit);
        Assert.Equal("This install script does not accept that option.", stderr.Trim());
    }

    [Fact]
    public async Task Install_Source_InvalidPath_FailsWithFixedMessage()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var badPath = Path.Combine(Path.GetTempPath(), "sv-not-a-repo-" + Guid.NewGuid().ToString("N"));
        var (exit, _, stderr) = await RunInstallScriptAsync(home, ["--source", badPath]);

        Assert.Equal(1, exit);
        Assert.Equal("The source path is not valid.", stderr.Trim());
    }

    [Fact]
    public async Task Install_Source_WithFixture_FailsMutualExclusion()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var fixture = CreateFixture("1.0.0", "linux-x64");
        var (exit, _, stderr) = await RunInstallScriptAsync(
            home,
            ["--source", RepoRoot],
            extraEnvironment: new Dictionary<string, string>
            {
                ["SV_INSTALL_FIXTURE"] = fixture,
            });

        Assert.Equal(1, exit);
        Assert.Equal("The source and fixture options cannot be used together.", stderr.Trim());
    }

    [Fact]
    public async Task Install_Source_FromClone_PlacesSvAndReceipt()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");
        Assert.SkipUnless(DotnetAvailable(), "dotnet is required for install --source tests.");

        var home = CreateTempHome();
        var (exit, stdout, _) = await RunInstallScriptAsync(home, ["--source", RepoRoot], rid: HostLinuxRid);

        Assert.Equal(0, exit);
        Assert.Equal("Installed sv 0.0.1. Open a new terminal to start sv.", stdout.Trim());
        var svPath = Path.Combine(home, ".local", "bin", "sv");
        var receipt = SupportReceiptPath(home);
        Assert.True(File.Exists(svPath));
        Assert.True(File.Exists(receipt));
        Assert.Contains(ProductLine, await File.ReadAllTextAsync(receipt, CancellationToken));
        Assert.True(File.Exists(SupportUninstallPath(home)));
        var version = await RunSvVersionAsync(svPath);
        Assert.Equal("sv 0.0.1", version);
    }

    [Fact]
    public async Task Install_Fixture_PlacesSvAndReceipt()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var fixture = CreateFixture("1.0.0", "linux-x64");

        var (exit, stdout, _) = await RunInstallAsync(home, fixture, rid: "linux-x64");

        Assert.Equal(0, exit);
        Assert.Equal("Installed sv 1.0.0. Open a new terminal to start sv.", stdout.Trim());
        var svPath = Path.Combine(home, ".local", "bin", "sv");
        var receipt = SupportReceiptPath(home);
        Assert.True(File.Exists(svPath));
        Assert.True(File.Exists(receipt));
        Assert.Contains(ProductLine, await File.ReadAllTextAsync(receipt, CancellationToken));
        Assert.True(File.Exists(SupportUninstallPath(home)));
    }

    [Fact]
    public async Task Install_FreshUsesNewSupportPaths()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var fixture = CreateFixture("1.0.0", "linux-x64");
        await RunInstallAsync(home, fixture, rid: "linux-x64");

        Assert.False(Directory.Exists(LegacySupportPath(home)));
        Assert.True(Directory.Exists(SupportPath(home)));
    }

    [Fact]
    public async Task Install_LegacyReceipt_MigratesAndUpgrades()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var svPath = Path.Combine(home, ".local", "bin", "sv");
        var legacySupport = LegacySupportPath(home);
        Directory.CreateDirectory(legacySupport);
        await WriteFakeSvAsync(Path.GetDirectoryName(svPath)!, "1.0.0");
        await File.WriteAllTextAsync(
            Path.Combine(legacySupport, "install-receipt.txt"),
            $"{LegacyProductLine}{Environment.NewLine}binary={svPath}{Environment.NewLine}",
            CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(legacySupport, "uninstall-sv.sh"), "#!/bin/sh\n", CancellationToken);

        var upgrade = CreateFixture("1.0.1", "linux-x64");
        var (exit, stdout, _) = await RunInstallAsync(home, upgrade, rid: "linux-x64");

        Assert.Equal(0, exit);
        Assert.StartsWith("Installed sv 1.0.1", stdout.Trim(), StringComparison.Ordinal);
        Assert.False(Directory.Exists(legacySupport));
        Assert.Contains(ProductLine, await File.ReadAllTextAsync(SupportReceiptPath(home), CancellationToken));
        Assert.Equal("sv 1.0.1", (await RunSvVersionAsync(svPath)).Trim());
    }

    [Theory]
    [InlineData("linux-x64")]
    [InlineData("linux-arm64")]
    public async Task Install_Fixture_SelectsAssetByRid(string rid)
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var fixture = CreateFixture("2.0.0", rid);

        var (exit, stdout, _) = await RunInstallAsync(home, fixture, rid: rid);

        Assert.Equal(0, exit);
        Assert.StartsWith("Installed sv 2.0.0", stdout.Trim(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Install_ChecksumMismatch_LeavesExistingSvUnchanged()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var fixture = CreateFixture("1.0.0", "linux-x64");
        await RunInstallAsync(home, fixture, rid: "linux-x64");
        var svPath = Path.Combine(home, ".local", "bin", "sv");
        var before = await File.ReadAllBytesAsync(svPath, CancellationToken);

        var badFixture = CreateFixture("1.0.1", "linux-x64", tamperChecksum: true);
        var (exit, _, stderr) = await RunInstallAsync(home, badFixture, rid: "linux-x64");

        Assert.Equal(1, exit);
        Assert.Equal("The release cannot be obtained. The checksum check failed.", stderr.Trim());
        var after = await File.ReadAllBytesAsync(svPath, CancellationToken);
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task Install_MissingAsset_FailsWithoutCreatingSv()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var fixture = CreateFixture("1.0.0", "linux-x64");
        File.Delete(Path.Combine(fixture, "sv-linux-x64"));

        var (exit, _, stderr) = await RunInstallAsync(home, fixture, rid: "linux-x64");

        Assert.Equal(1, exit);
        Assert.Equal("The release cannot be obtained.", stderr.Trim());
        Assert.False(File.Exists(Path.Combine(home, ".local", "bin", "sv")));
    }

    [Fact]
    public async Task Install_DestinationWithoutReceipt_FailsNameTaken()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        Directory.CreateDirectory(Path.Combine(home, ".local", "bin"));
        await File.WriteAllTextAsync(Path.Combine(home, ".local", "bin", "sv"), "foreign", CancellationToken);

        var fixture = CreateFixture("1.0.0", "linux-x64");
        var (exit, _, stderr) = await RunInstallAsync(home, fixture, rid: "linux-x64");

        Assert.Equal(1, exit);
        Assert.Equal("The name sv is already taken.", stderr.Trim());
        Assert.Equal("foreign", await File.ReadAllTextAsync(Path.Combine(home, ".local", "bin", "sv"), CancellationToken));
    }

    [Fact]
    public async Task Install_AnotherSvEarlierOnPath_FailsNameTaken()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var otherBin = Path.Combine(home, "other-bin");
        Directory.CreateDirectory(otherBin);
        await WriteFakeSvAsync(otherBin, "1.9.9", executableName: "sv");

        var path = $"{otherBin}:{Path.Combine(home, ".local", "bin")}:/usr/bin:/bin";
        var fixture = CreateFixture("1.0.0", "linux-x64");
        var (exit, _, stderr) = await RunInstallAsync(home, fixture, path: path, rid: "linux-x64");

        Assert.Equal(1, exit);
        Assert.Equal("The name sv is already taken.", stderr.Trim());
    }

    [Fact]
    public async Task Install_SameVersionReinstall_SucceedsWithoutChangingBytes()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var fixture = CreateFixture("1.0.0", "linux-x64");
        await RunInstallAsync(home, fixture, rid: "linux-x64");
        var svPath = Path.Combine(home, ".local", "bin", "sv");
        var before = await File.ReadAllBytesAsync(svPath, CancellationToken);

        var (exit, stdout, _) = await RunInstallAsync(home, fixture, rid: "linux-x64");

        Assert.Equal(0, exit);
        Assert.Equal("Installed sv 1.0.0. Open a new terminal to start sv.", stdout.Trim());
        Assert.Equal(before, await File.ReadAllBytesAsync(svPath, CancellationToken));
    }

    [Fact]
    public async Task Install_NewerInstalled_DoesNotDowngrade()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var newer = CreateFixture("2.0.0", "linux-x64");
        await RunInstallAsync(home, newer, rid: "linux-x64");

        var older = CreateFixture("1.0.0", "linux-x64");
        var (exit, stdout, _) = await RunInstallAsync(home, older, rid: "linux-x64");

        Assert.Equal(0, exit);
        Assert.Equal("sv 2.0.0 is already installed.", stdout.Trim());
        var version = await RunSvVersionAsync(Path.Combine(home, ".local", "bin", "sv"));
        Assert.Equal("sv 2.0.0", version.Trim());
    }

    [Fact]
    public async Task Install_PreviewOnDisk_ReplacedByFinishedCandidate()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var svPath = Path.Combine(home, ".local", "bin", "sv");
        await WriteFakeSvAsync(Path.GetDirectoryName(svPath)!, "1.0.0-preview.1");
        var support = LegacySupportPath(home);
        Directory.CreateDirectory(support);
        await File.WriteAllTextAsync(
            Path.Combine(support, "install-receipt.txt"),
            $"{LegacyProductLine}{Environment.NewLine}binary={svPath}{Environment.NewLine}",
            CancellationToken);

        var finished = CreateFixture("1.0.0", "linux-x64");
        var (exit, stdout, _) = await RunInstallAsync(home, finished, rid: "linux-x64");

        Assert.Equal(0, exit);
        Assert.StartsWith("Installed sv 1.0.0", stdout.Trim(), StringComparison.Ordinal);
        var version = await RunSvVersionAsync(svPath);
        Assert.Equal("sv 1.0.0", version.Trim());
    }

    [Fact]
    public async Task Uninstall_Offline_RemovesBinaryAndSucceedsTwice()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var fixture = CreateFixture("1.0.0", "linux-x64");
        await RunInstallAsync(home, fixture, rid: "linux-x64");
        var svPath = Path.Combine(home, ".local", "bin", "sv");
        var uninstall = SupportUninstallPath(home);

        var (exit1, stdout1, _) = await RunBashAsync(uninstall, home, path: null);
        Assert.Equal(0, exit1);
        Assert.Equal("sv was removed.", stdout1.Trim());
        Assert.False(File.Exists(svPath));

        var (exit2, stdout2, _) = await RunBashAsync(UninstallScriptSource, home, path: null);
        Assert.Equal(0, exit2);
        Assert.Equal("sv was not installed.", stdout2.Trim());
    }

    [Fact]
    public async Task Uninstall_PreservesSiblingSvOutsideInstallPath()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var siblingDir = Path.Combine(home, "sibling");
        Directory.CreateDirectory(siblingDir);
        await WriteFakeSvAsync(siblingDir, "9.9.9");

        var fixture = CreateFixture("1.0.0", "linux-x64");
        await RunInstallAsync(home, fixture, rid: "linux-x64");
        var uninstall = SupportUninstallPath(home);
        await RunBashAsync(uninstall, home, path: null);

        Assert.True(File.Exists(Path.Combine(siblingDir, "sv")));
    }

    [Fact]
    public async Task Uninstall_StopBeforeRename_LeavesPreviousSvRunnable()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var fixture = CreateFixture("1.0.0", "linux-x64");
        await RunInstallAsync(home, fixture, rid: "linux-x64");
        var svPath = Path.Combine(home, ".local", "bin", "sv");
        var uninstall = SupportUninstallPath(home);

        await RunBashAsync(
            uninstall,
            home,
            path: null,
            extraEnvironment: new Dictionary<string, string>
            {
                ["SV_INSTALL_FIXTURE"] = fixture,
                ["SV_UNINSTALL_STOP_BEFORE_RENAME"] = "1",
            });

        Assert.True(File.Exists(svPath));
        var version = await RunSvVersionAsync(svPath);
        Assert.Equal("sv 1.0.0", version.Trim());
    }

    [Fact]
    public async Task Install_Transcript_DoesNotExposeVaultOrSecretAndDoesNotTouchAppRepo()
    {
        Assert.SkipUnless(BashPath is not null, "bash is required for install script fixtures.");

        var home = CreateTempHome();
        var appDir = Path.Combine(home, "sample-app");
        Directory.CreateDirectory(appDir);
        await File.WriteAllTextAsync(Path.Combine(appDir, "solo-vault.json"), "{}", CancellationToken);

        var fixture = CreateFixture("1.0.0", "linux-x64");
        var (exit, stdout, stderr) = await RunInstallAsync(home, fixture, rid: "linux-x64", workingDirectory: appDir);

        Assert.Equal(0, exit);
        var transcript = stdout + stderr;
        Assert.DoesNotContain(VaultSentinel, transcript, StringComparison.Ordinal);
        Assert.DoesNotContain(SecretSentinel, transcript, StringComparison.Ordinal);
        var appFiles = Directory.GetFiles(appDir).Select(Path.GetFileName).ToArray();
        Assert.Single(appFiles);
        Assert.Equal("solo-vault.json", appFiles[0]);
    }

    private static string SupportPath(string home) =>
        Path.Combine(home, ".local", "share", SupportSegment);

    private static string LegacySupportPath(string home) =>
        Path.Combine(home, ".local", "share", LegacySupportSegment);

    private static string SupportReceiptPath(string home) =>
        Path.Combine(SupportPath(home), "install-receipt.txt");

    private static string SupportUninstallPath(string home) =>
        Path.Combine(SupportPath(home), "uninstall-sv.sh");

    private static string CreateTempHome()
    {
        var home = Path.Combine(Path.GetTempPath(), "sv-install-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(home);
        Directory.CreateDirectory(Path.Combine(home, ".local", "bin"));
        return home;
    }

    private static string CreateFixture(
        string version,
        string rid,
        bool isFinished = true,
        bool tamperChecksum = false)
    {
        var dir = Path.Combine(Path.GetTempPath(), "sv-fixture-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);

        var assetName = rid switch
        {
            "linux-x64" => "sv-linux-x64",
            "linux-arm64" => "sv-linux-arm64",
            _ => "sv-linux-x64",
        };

        var identity = isFinished ? version : version;
        WriteFakeSvAsset(Path.Combine(dir, assetName), identity);

        var sumsPath = Path.Combine(dir, "SHA256SUMS");
        RunProcess(BashPath!, ["-c", $"sha256sum '{assetName}' > SHA256SUMS"], dir);

        if (tamperChecksum)
        {
            var text = File.ReadAllText(sumsPath);
            File.WriteAllText(sumsPath, text.Replace('a', 'b').Replace('A', 'B'));
        }

        return dir;
    }

    private static void WriteFakeSvAsset(string path, string version)
    {
        var script = new StringBuilder();
        script.AppendLine("#!/bin/sh");
        script.AppendLine("if [ \"$1\" = \"--version\" ]; then");
        script.Append("  echo \"sv ");
        script.Append(version);
        script.AppendLine("\"");
        script.AppendLine("  exit 0");
        script.AppendLine("fi");
        script.AppendLine("exit 1");
        File.WriteAllText(path, script.ToString());
        RunProcess(BashPath!, ["-c", $"chmod +x '{path}'"], Path.GetDirectoryName(path)!);
    }

    private static async Task WriteFakeSvAsync(string directory, string version, string executableName = "sv")
    {
        var path = Path.Combine(directory, executableName);
        WriteFakeSvAsset(path, version);
        await Task.CompletedTask;
    }

    private static async Task<(int Exit, string Stdout, string Stderr)> RunInstallAsync(
        string home,
        string fixture,
        string? path = null,
        string rid = "linux-x64",
        string? workingDirectory = null)
    {
        path ??= $"{Path.Combine(home, ".local", "bin")}:/usr/bin:/bin";
        return await RunBashAsync(
            InstallScript,
            home,
            path,
            workingDirectory ?? RepoRoot,
            new Dictionary<string, string>
            {
                ["SV_INSTALL_FIXTURE"] = fixture,
                ["SV_INSTALL_HOME"] = home,
                ["SV_INSTALL_RID"] = rid,
            });
    }

    private static async Task<(int Exit, string Stdout, string Stderr)> RunInstallScriptAsync(
        string home,
        IReadOnlyList<string> scriptArguments,
        string? path = null,
        string rid = "linux-x64",
        Dictionary<string, string>? extraEnvironment = null,
        string? workingDirectory = null)
    {
        path ??= $"{Path.Combine(home, ".local", "bin")}:/usr/bin:/bin";
        var environment = new Dictionary<string, string>
        {
            ["SV_INSTALL_HOME"] = home,
            ["SV_INSTALL_RID"] = rid,
        };
        if (extraEnvironment is not null)
        {
            foreach (var pair in extraEnvironment)
            {
                environment[pair.Key] = pair.Value;
            }
        }

        return await RunBashAsync(
            InstallScript,
            home,
            path,
            workingDirectory ?? RepoRoot,
            environment,
            scriptArguments);
    }

    private static async Task<(int Exit, string Stdout, string Stderr)> RunBashAsync(
        string script,
        string home,
        string? path,
        string? workingDirectory = null,
        Dictionary<string, string>? extraEnvironment = null,
        IReadOnlyList<string>? scriptArguments = null)
    {
        var psi = new ProcessStartInfo
        {
            FileName = BashPath!,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = workingDirectory ?? RepoRoot,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add(script);
        if (scriptArguments is not null)
        {
            foreach (var argument in scriptArguments)
            {
                psi.ArgumentList.Add(argument);
            }
        }

        psi.Environment["HOME"] = home;
        psi.Environment["SV_INSTALL_HOME"] = home;
        psi.Environment["PATH"] = path
            ?? Environment.GetEnvironmentVariable("PATH")
            ?? "/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin";

        if (extraEnvironment is not null)
        {
            foreach (var pair in extraEnvironment)
            {
                psi.Environment[pair.Key] = pair.Value;
            }
        }

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start bash.");
        var stdout = await process.StandardOutput.ReadToEndAsync(CancellationToken);
        var stderr = await process.StandardError.ReadToEndAsync(CancellationToken);
        await process.WaitForExitAsync(CancellationToken);
        return (process.ExitCode, stdout, stderr);
    }

    private static async Task<string> RunSvVersionAsync(string svPath)
    {
        var psi = new ProcessStartInfo
        {
            FileName = svPath,
            Arguments = "--version",
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start sv.");
        var output = await process.StandardOutput.ReadToEndAsync(CancellationToken);
        await process.WaitForExitAsync(CancellationToken);
        return output.Trim();
    }

    private static void RunProcess(string fileName, IReadOnlyList<string> arguments, string workingDirectory)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            psi.ArgumentList.Add(argument);
        }

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start process.");
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(process.StandardError.ReadToEnd());
        }
    }

    private static string? FindBash()
    {
        foreach (var candidate in new[] { "/bin/bash", "/usr/bin/bash" })
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static string HostLinuxRid =>
        RuntimeInformation.ProcessArchitecture == Architecture.Arm64
            ? "linux-arm64"
            : "linux-x64";

    private static bool DotnetAvailable()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = "--version",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            using var process = Process.Start(psi);
            if (process is null)
            {
                return false;
            }

            process.WaitForExit();
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "SoloDevVault.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate repository root.");
    }
}
