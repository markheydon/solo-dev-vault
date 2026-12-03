using System.Runtime.InteropServices;
using SoloDevVault.ChildProcess;

namespace SoloDevVault.Tests.ChildProcess;

/// <summary>
/// WSL, the Dev Container, and GitHub Codespaces run the Linux path for child-process tests.
/// </summary>
[Collection("SoloDevVaultDirectoryMutating")]
public sealed class ChildProcessHostTests
{
    private const string ValueSentinel = "__solo_vault_child_sentinel_value__";
    private const string NameSentinel = "__solo_vault_child_sentinel_name__";

    private readonly ChildProcessHost _host = new();

    [Fact]
    public async Task RunAsync_BlankProgram_ReturnsProgramMissingWithoutSentinelFromEnvironment()
    {
        var outcome = await _host.RunAsync(
            "  \t  ",
            environment: [new EnvironmentAssignment("not legal!", ValueSentinel)]);

        AssertFailed(outcome, ChildRunFailureKind.Program, ChildRunMessages.ProgramMissing);
        Assert.DoesNotContain(ValueSentinel, outcome.Failure!.Message);
    }

    [Fact]
    public async Task RunAsync_NullEnvironmentEntry_ReturnsEnvironmentNameCheckWithoutSentinels()
    {
        var outcome = await _host.RunAsync(
            "/bin/sh",
            environment: [null!]);

        AssertFailed(outcome, ChildRunFailureKind.EnvironmentName, ChildRunMessages.EnvironmentNameCheck);
        Assert.DoesNotContain(ValueSentinel, outcome.Failure!.Message);
        Assert.Null(outcome.Failure.ProgramName);
    }

    [Fact]
    public async Task RunAsync_IllegalEnvironmentName_ReturnsEnvironmentNameCheckWithoutSentinels()
    {
        var outcome = await _host.RunAsync(
            "/bin/sh",
            environment: [new EnvironmentAssignment(NameSentinel + "!", ValueSentinel)]);

        AssertFailed(outcome, ChildRunFailureKind.EnvironmentName, ChildRunMessages.EnvironmentNameCheck);
        Assert.DoesNotContain(NameSentinel, outcome.Failure!.Message);
        Assert.DoesNotContain(ValueSentinel, outcome.Failure.Message);
        Assert.Null(outcome.Failure.ProgramName);
    }

    [Fact]
    public async Task RunAsync_PathAndPathDuplicate_ReturnsDuplicateMessageWithBothNamesNotValues()
    {
        var outcome = await _host.RunAsync(
            "/bin/sh",
            environment:
            [
                new EnvironmentAssignment("PATH", ValueSentinel + "-a"),
                new EnvironmentAssignment("Path", ValueSentinel + "-b"),
            ]);

        AssertFailed(outcome, ChildRunFailureKind.Duplicate, null);
        Assert.Contains("PATH", outcome.Failure!.Message);
        Assert.Contains("Path", outcome.Failure.Message);
        Assert.Contains("duplicates", outcome.Failure.Message);
        Assert.DoesNotContain(ValueSentinel, outcome.Failure.Message);
        Assert.Equal("PATH", outcome.Failure.FirstEnvironmentName);
        Assert.Equal("Path", outcome.Failure.SecondEnvironmentName);
    }

    [Fact]
    public async Task RunAsync_ValueWithNullCharacter_ReturnsStartFailedWithoutValue()
    {
        const string program = "/bin/sh";
        var outcome = await _host.RunAsync(
            program,
            environment: [new EnvironmentAssignment("VAR_A", "before\0after")]);

        AssertFailed(outcome, ChildRunFailureKind.StartFailed, ChildRunMessages.StartFailed(program));
        Assert.Contains(program, outcome.Failure!.Message);
        Assert.DoesNotContain(ValueSentinel, outcome.Failure.Message);
        Assert.DoesNotContain("before", outcome.Failure.Message);
        Assert.Null(outcome.ExitCode);
    }

    [Fact]
    public async Task RunAsync_NullArgument_ReturnsStartFailedWithoutExitCode()
    {
        const string program = "/bin/sh";
        var outcome = await _host.RunAsync(program, arguments: ["-c", "exit 0", null!]);

        AssertFailed(outcome, ChildRunFailureKind.StartFailed, ChildRunMessages.StartFailed(program));
        Assert.Null(outcome.ExitCode);
    }

    [Fact]
    public async Task RunAsync_ExitingZero_ReturnsExitedWithZero()
    {
        var outcome = await _host.RunAsync("/bin/sh", ["-c", "exit 0"]);
        Assert.Equal(ChildRunOutcomeKind.Exited, outcome.Kind);
        Assert.Equal(0, outcome.ExitCode);
        Assert.Null(outcome.Failure);
    }

    [Fact]
    public async Task RunAsync_ExitingThree_ReturnsExitedWithThree()
    {
        var outcome = await _host.RunAsync("/bin/sh", ["-c", "exit 3"]);
        Assert.Equal(ChildRunOutcomeKind.Exited, outcome.Kind);
        Assert.Equal(3, outcome.ExitCode);
    }

    [Fact]
    public async Task RunAsync_MissingExecutable_ReturnsStartFailedWithoutSentinelOrExitCode()
    {
        const string program = "/solo-vault/no/executable-9c4e2a";
        var outcome = await _host.RunAsync(
            program,
            environment: [new EnvironmentAssignment("VAR_A", ValueSentinel)]);

        AssertFailed(outcome, ChildRunFailureKind.StartFailed, ChildRunMessages.StartFailed(program));
        Assert.Null(outcome.ExitCode);
        Assert.DoesNotContain(ValueSentinel, outcome.Failure!.Message);
    }

    [Fact]
    public async Task RunAsync_OneAssignment_ChildSeesValueParentDoesNot()
    {
        const string name = "SOLO_VAULT_CHILD_PROBE";
        const string value = "probe-known-value";
        var prior = Environment.GetEnvironmentVariable(name);
        try
        {
            Environment.SetEnvironmentVariable(name, null);

            var outcome = await _host.RunAsync(
                "/bin/sh",
                ["-c", $"test \"${name}\" = '{value}'"],
                [new EnvironmentAssignment(name, value)]);

            Assert.Equal(ChildRunOutcomeKind.Exited, outcome.Kind);
            Assert.Equal(0, outcome.ExitCode);
            Assert.Null(Environment.GetEnvironmentVariable(name));
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, prior);
        }
    }

    [Fact]
    public async Task RunAsync_ReplacesNameForChildOnly_ParentKeepsOriginalValue()
    {
        const string name = "SOLO_VAULT_CHILD_REPLACE";
        const string parentValue = "parent-original";
        const string childValue = "child-supplied";
        var prior = Environment.GetEnvironmentVariable(name);
        try
        {
            Environment.SetEnvironmentVariable(name, parentValue);

            var outcome = await _host.RunAsync(
                "/bin/sh",
                ["-c", $"test \"${name}\" = '{childValue}'"],
                [new EnvironmentAssignment(name, childValue)]);

            Assert.Equal(ChildRunOutcomeKind.Exited, outcome.Kind);
            Assert.Equal(0, outcome.ExitCode);
            Assert.Equal(parentValue, Environment.GetEnvironmentVariable(name));
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, prior);
        }
    }

    [Fact]
    public async Task RunAsync_EmptyAssignmentValue_ChildSeesEmptyText()
    {
        const string name = "SOLO_VAULT_CHILD_EMPTY";
        var prior = Environment.GetEnvironmentVariable(name);
        try
        {
            Environment.SetEnvironmentVariable(name, null);

            var outcome = await _host.RunAsync(
                "/bin/sh",
                ["-c", $"test -z \"${name}\" "],
                [new EnvironmentAssignment(name, "")]);

            Assert.Equal(ChildRunOutcomeKind.Exited, outcome.Kind);
            Assert.Equal(0, outcome.ExitCode);
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, prior);
        }
    }

    [Fact]
    public async Task RunAsync_MultilineValue_ChildReceivesUnchangedWhenAccepted()
    {
        const string name = "SOLO_VAULT_CHILD_MULTI";
        const string value = "line-one\nline-two";
        var prior = Environment.GetEnvironmentVariable(name);
        try
        {
            Environment.SetEnvironmentVariable(name, null);

            var outcome = await _host.RunAsync(
                "/bin/sh",
                [
                    "-c",
                    $"v=$(printf '%s' \"${name}\"); want=$(printf 'line-one\\nline-two'); [ \"$v\" = \"$want\" ]",
                ],
                [new EnvironmentAssignment(name, value)]);

            Assert.Equal(ChildRunOutcomeKind.Exited, outcome.Kind);
            Assert.Equal(0, outcome.ExitCode);
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, prior);
        }
    }

    [Fact]
    public async Task RunAsync_NoEnvironmentAssignments_StillStartsProgram()
    {
        var outcome = await _host.RunAsync("/bin/sh", ["-c", "exit 0"], []);
        Assert.Equal(ChildRunOutcomeKind.Exited, outcome.Kind);
        Assert.Equal(0, outcome.ExitCode);
    }

    [Fact]
    public async Task RunAsync_NullEnvironmentList_StillStartsProgram()
    {
        var outcome = await _host.RunAsync("/bin/sh", ["-c", "exit 0"], null);
        Assert.Equal(ChildRunOutcomeKind.Exited, outcome.Kind);
        Assert.Equal(0, outcome.ExitCode);
    }

    [Fact]
    public async Task RunAsync_ArgumentsWithSpaceAndPipe_PassAsSingleEntries()
    {
        var outcome = await _host.RunAsync(
            "/bin/sh",
            ["-c", "[ \"$1\" = 'has space' ] && [ \"$2\" = 'has|pipe' ]", "_", "has space", "has|pipe"]);

        Assert.Equal(ChildRunOutcomeKind.Exited, outcome.Kind);
        Assert.Equal(0, outcome.ExitCode);
    }

    [Fact]
    public async Task RunAsync_WorkingDirectory_UnchangedAfterRun()
    {
        var before = Directory.GetCurrentDirectory();
        var outcome = await _host.RunAsync("/bin/sh", ["-c", "cd /tmp"]);
        Assert.Equal(ChildRunOutcomeKind.Exited, outcome.Kind);
        Assert.Equal(before, Directory.GetCurrentDirectory());
    }

    [Fact]
    public async Task RunAsync_ChildStartsInParentWorkingDirectory()
    {
        var cwd = Directory.GetCurrentDirectory();
        var outcome = await _host.RunAsync(
            "/bin/sh",
            ["-c", $"test \"$(pwd)\" = '{cwd.Replace("'", "'\\''")}'"]);

        Assert.Equal(ChildRunOutcomeKind.Exited, outcome.Kind);
        Assert.Equal(0, outcome.ExitCode);
    }

    [Fact]
    public void BuildProcessStartInfo_UsesInheritedStreamsAndCallerArgumentsInOrder()
    {
        var startInfo = ChildProcessHost.BuildProcessStartInfo(
            "/bin/sh",
            ["-c", "exit 0", "third"],
            []);

        Assert.False(startInfo.UseShellExecute);
        Assert.False(startInfo.RedirectStandardInput);
        Assert.False(startInfo.RedirectStandardError);
        Assert.False(startInfo.RedirectStandardOutput);
        Assert.True(string.IsNullOrEmpty(startInfo.WorkingDirectory));
        Assert.Equal(["-c", "exit 0", "third"], startInfo.ArgumentList.ToArray());
    }

    [Fact]
    public void EnvironmentAssignment_ToString_DoesNotContainValue()
    {
        var assignment = new EnvironmentAssignment("VAR_A", ValueSentinel);
        Assert.Equal("EnvironmentAssignment", assignment.ToString());
        Assert.DoesNotContain(ValueSentinel, assignment.ToString());
    }

    [Fact]
    public async Task RunAsync_ProgramNameWithBrace_ReturnsStartFailedWithoutFormatException()
    {
        const string program = "no-such-program{brace";
        var outcome = await _host.RunAsync(
            program,
            ["-c", "exit 0"],
            [new EnvironmentAssignment("VAR_A", ValueSentinel)]);

        AssertFailed(outcome, ChildRunFailureKind.StartFailed, ChildRunMessages.StartFailed(program));
        Assert.DoesNotContain(ValueSentinel, outcome.Failure!.Message);
    }

    [Fact]
    public async Task RunAsync_WindowsCmdFileOnly_ReturnsStartFailedWithoutSentinel()
    {
        Assert.SkipUnless(
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows),
            "Windows-only batch policy is exercised on a Windows agent.");

        var cmdPath = Path.Combine(Path.GetTempPath(), $"solo-vault-test-{Guid.NewGuid():N}.cmd");
        await File.WriteAllTextAsync(cmdPath, "@echo off\r\nexit 0\r\n", TestContext.Current.CancellationToken);
        try
        {
            var outcome = await _host.RunAsync(
                cmdPath,
                environment: [new EnvironmentAssignment("VAR_A", ValueSentinel)]);

            AssertFailed(outcome, ChildRunFailureKind.StartFailed, ChildRunMessages.StartFailed(cmdPath));
            Assert.DoesNotContain(ValueSentinel, outcome.Failure!.Message);
            Assert.Null(outcome.ExitCode);
        }
        finally
        {
            File.Delete(cmdPath);
        }
    }

    [Fact]
    public async Task RunAsync_WindowsBareNameResolvingOnlyToCmd_ReturnsStartFailedWithoutSentinel()
    {
        Assert.SkipUnless(
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows),
            "Windows-only batch policy is exercised on a Windows agent.");

        var dir = Path.Combine(Path.GetTempPath(), $"solo-vault-cmd-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        var programName = $"solo-vault-{Guid.NewGuid():N}";
        var cmdPath = Path.Combine(dir, programName + ".cmd");
        await File.WriteAllTextAsync(cmdPath, "@echo off\r\nexit 0\r\n", TestContext.Current.CancellationToken);
        try
        {
            var outcome = await _host.RunAsync(
                programName,
                environment:
                [
                    new EnvironmentAssignment("PATH", dir),
                    new EnvironmentAssignment("VAR_A", ValueSentinel),
                ]);

            AssertFailed(outcome, ChildRunFailureKind.StartFailed, ChildRunMessages.StartFailed(programName));
            Assert.DoesNotContain(ValueSentinel, outcome.Failure!.Message);
            Assert.Null(outcome.ExitCode);
        }
        finally
        {
            File.Delete(cmdPath);
            Directory.Delete(dir);
        }
    }

    private static void AssertFailed(
        ChildRunOutcome outcome,
        ChildRunFailureKind expectedKind,
        string? expectedMessage)
    {
        Assert.Equal(ChildRunOutcomeKind.Failed, outcome.Kind);
        Assert.NotNull(outcome.Failure);
        Assert.Equal(expectedKind, outcome.Failure.Kind);
        if (expectedMessage is not null)
        {
            Assert.Equal(expectedMessage, outcome.Failure.Message);
        }

        Assert.Null(outcome.ExitCode);
    }
}
