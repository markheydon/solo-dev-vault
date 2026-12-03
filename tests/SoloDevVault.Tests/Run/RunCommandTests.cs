using System.Text;
using NSubstitute;
using SoloDevVault.ChildProcess;
using SoloDevVault.Manifest;
using SoloDevVault.Run;
using SoloDevVault.Secrets;
using SoloDevVault.Tests.Manifest;

namespace SoloDevVault.Tests.Run;

[Collection("SoloDevVaultDirectoryMutating")]
public sealed class RunCommandTests
{
    private const string Vault = "mark-dev-secrets";
    private const string ValueSentinel = "__solo_vault_run_sentinel_value__";
    private const string CanonicalManifest = """
        {
          "vault": "mark-dev-secrets",
          "environment": {
            "FREEAGENT_CLIENT_ID": "freeagent-sandbox-client-id",
            "FREEAGENT_CLIENT_SECRET": "freeagent-sandbox-client-secret"
          }
        }
        """;

    private static readonly CancellationToken CancellationToken = TestContext.Current.CancellationToken;

    [Fact]
    public async Task ExecuteAsync_NoWords_ReturnsOneWithUnknownCommandMessage()
    {
        await AssertFailureAsync(
            [],
            RunMessages.UnknownCommand,
            gatewayMustNotRun: true,
            manifestRequired: false);
    }

    [Fact]
    public async Task ExecuteAsync_NullArguments_ReturnsOneWithUnknownCommandMessage()
    {
        await AssertFailureAsync(
            null,
            RunMessages.UnknownCommand,
            gatewayMustNotRun: true,
            manifestRequired: false);
    }

    [Fact]
    public async Task ExecuteAsync_FirstWordNotRun_ReturnsOneWithUnknownCommandMessage()
    {
        await AssertFailureAsync(
            ["doctor", "/bin/sh"],
            RunMessages.UnknownCommand,
            gatewayMustNotRun: true,
            manifestRequired: false);
    }

    [Fact]
    public async Task ExecuteAsync_RunWithNoProgram_ReturnsOneWithProgramMissingMessage()
    {
        await AssertFailureAsync(
            ["run"],
            RunMessages.ProgramMissing,
            gatewayMustNotRun: true,
            manifestRequired: false);
    }

    [Fact]
    public async Task ExecuteAsync_RunWithWhitespaceProgram_ReturnsOneWithProgramMissingMessage()
    {
        await AssertFailureAsync(
            ["run", "  \t  "],
            RunMessages.ProgramMissing,
            gatewayMustNotRun: true,
            manifestRequired: false);
    }

    [Fact]
    public async Task ExecuteAsync_ProgramBeginsWithDash_ReturnsOneWithOptionsMessage()
    {
        await AssertFailureAsync(
            ["run", "--profile", "sandbox", "/bin/sh"],
            RunMessages.OptionsNotAccepted,
            gatewayMustNotRun: true,
            manifestRequired: false);
    }

    [Fact]
    public async Task ExecuteAsync_NoManifestInCurrentDirectory_ReturnsOneWithoutGatewayCall()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        await using var scope = await RunInEmptyDirectoryAsync();

        var exit = await ExecuteAsync(CreateCommand(gateway), ["run", "/bin/sh"], scope.Error);

        Assert.Equal(1, exit);
        Assert.Equal(RunMessages.NoManifestInCurrentDirectory, scope.ErrorText);
        await gateway.DidNotReceive().PrepareSignInAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsync_ParentDirectoryManifestIgnored_ReturnsOneWithoutGatewayCall()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        var parent = Path.Combine(Path.GetTempPath(), "solo-vault-run-parent-" + Guid.NewGuid().ToString("N"));
        var child = Path.Combine(parent, "child");
        Directory.CreateDirectory(child);
        await File.WriteAllTextAsync(Path.Combine(parent, RepositoryManifestReader.FileName), CanonicalManifest, CancellationToken);

        var prior = Directory.GetCurrentDirectory();
        try
        {
            Directory.SetCurrentDirectory(child);
            var exit = await ExecuteAsync(CreateCommand(gateway), ["run", "/bin/sh"], new StringWriter());

            Assert.Equal(1, exit);
            await gateway.DidNotReceive().PrepareSignInAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        }
        finally
        {
            Directory.SetCurrentDirectory(prior);
            Directory.Delete(parent, recursive: true);
        }
    }

    [Fact]
    public async Task ExecuteAsync_RejectedManifest_ReturnsDiagnosticOnlyWithoutSentinelOrGateway()
    {
        const string sentinel = "__solo_vault_reject_sentinel__";
        var json = $$"""
            {
              "vault": "mark-dev-secrets",
              "environment": {
                "{{sentinel}}!": "ok-name"
              }
            }
            """;

        var gateway = Substitute.For<IRequiredSecretGateway>();
        await using var scope = await RunInDirectoryWithManifestAsync(json);

        var exit = await ExecuteAsync(CreateCommand(gateway), ["run", "/bin/sh"], scope.Error);

        Assert.Equal(1, exit);
        Assert.Equal(scope.DiagnosticMessage, scope.ErrorText);
        Assert.DoesNotContain(sentinel, scope.ErrorText);
        await gateway.DidNotReceive().PrepareSignInAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsync_FirstSecretReadFails_ReturnsOneWithoutChildOrValueLeakage()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "freeagent-sandbox-client-id", CancellationToken)
            .Returns(SecretGatewayReadResult.Fail(
                new SecretGatewayFailure(SecretReadFailureKind.NotAllowed, DuringNamedRead: true)));

        await using var scope = await RunInDirectoryWithManifestAsync(CanonicalManifest);
        var exit = await ExecuteAsync(
            CreateCommand(gateway),
            ["run", "/bin/sh", "-c", "exit 0"],
            scope.Error);

        Assert.Equal(1, exit);
        Assert.Equal(
            SecretReadMessages.NotAllowed(Vault, "freeagent-sandbox-client-id"),
            scope.ErrorText);
        Assert.DoesNotContain(ValueSentinel, scope.ErrorText);
        Assert.Null(Environment.GetEnvironmentVariable("FREEAGENT_CLIENT_ID"));
    }

    [Theory]
    [InlineData(SecretReadFailureKind.NotSignedIn, false, Vault, "alpha")]
    [InlineData(SecretReadFailureKind.NotAllowed, true, Vault, "alpha")]
    [InlineData(SecretReadFailureKind.NoCurrentValue, true, Vault, "alpha")]
    [InlineData(SecretReadFailureKind.VaultUnreachable, true, Vault, "alpha")]
    [InlineData(SecretReadFailureKind.Unreadable, true, Vault, "alpha")]
    [InlineData(SecretReadFailureKind.Unreadable, false, Vault, "alpha")]
    public async Task ExecuteAsync_SecretReadDiagnosticKinds_ReturnFixedMessageAndExitOne(
        SecretReadFailureKind kind,
        bool duringNamedRead,
        string? vaultForMessage,
        string secretForRead)
    {
        const string manifest = """
            {
              "vault": "mark-dev-secrets",
              "environment": {
                "VAR_A": "alpha"
              }
            }
            """;

        var gateway = Substitute.For<IRequiredSecretGateway>();
        if (!duringNamedRead)
        {
            gateway.PrepareSignInAsync(Vault, CancellationToken).Returns(
                new SecretGatewayFailure(kind, DuringNamedRead: false));
        }
        else
        {
            gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
            gateway.ReadCurrentValueAsync(Vault, secretForRead, CancellationToken)
                .Returns(SecretGatewayReadResult.Fail(new SecretGatewayFailure(kind, DuringNamedRead: true)));
        }

        await using var scope = await RunInDirectoryWithManifestAsync(manifest);
        var exit = await ExecuteAsync(CreateCommand(gateway), ["run", "/bin/sh"], scope.Error);

        Assert.Equal(1, exit);
        var expected = SecretReadMessages.MessageFor(kind, vaultForMessage ?? Vault, secretForRead, duringNamedRead);
        Assert.Equal(expected, scope.ErrorText);
    }

    [Fact]
    public async Task ExecuteAsync_SecondSecretFails_ReturnsOneWithoutFirstValueInParentOrStderr()
    {
        const string firstValue = "first-success-value-not-leaked";
        const string manifest = """
            {
              "vault": "mark-dev-secrets",
              "environment": {
                "VAR_A": "first",
                "VAR_B": "second"
              }
            }
            """;

        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "first", CancellationToken)
            .Returns(SecretGatewayReadResult.Ok(firstValue));
        gateway.ReadCurrentValueAsync(Vault, "second", CancellationToken)
            .Returns(SecretGatewayReadResult.Fail(
                new SecretGatewayFailure(SecretReadFailureKind.NotAllowed, DuringNamedRead: true)));

        await using var scope = await RunInDirectoryWithManifestAsync(manifest);
        var exit = await ExecuteAsync(CreateCommand(gateway), ["run", "/bin/sh"], scope.Error);

        Assert.Equal(1, exit);
        Assert.DoesNotContain(firstValue, scope.ErrorText);
        Assert.Null(Environment.GetEnvironmentVariable("VAR_A"));
        Assert.Null(Environment.GetEnvironmentVariable("VAR_B"));
    }

    [Fact]
    public async Task ExecuteAsync_SuccessfulReadStartsChildWithMappedValues_ExitsZeroWithNoSoloDevVaultStderr()
    {
        const string idValue = "client-id-known";
        const string secretValue = "client-secret-known";

        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "freeagent-sandbox-client-id", CancellationToken)
            .Returns(SecretGatewayReadResult.Ok(idValue));
        gateway.ReadCurrentValueAsync(Vault, "freeagent-sandbox-client-secret", CancellationToken)
            .Returns(SecretGatewayReadResult.Ok(secretValue));

        var priorId = Environment.GetEnvironmentVariable("FREEAGENT_CLIENT_ID");
        var priorSecret = Environment.GetEnvironmentVariable("FREEAGENT_CLIENT_SECRET");

        await using var scope = await RunInDirectoryWithManifestAsync(CanonicalManifest);

        var script =
            "test \"$FREEAGENT_CLIENT_ID\" = '" + idValue + "' && " +
            "test \"$FREEAGENT_CLIENT_SECRET\" = '" + secretValue + "'";

        var cwdBeforeRun = Directory.GetCurrentDirectory();
        var exit = await ExecuteAsync(
            CreateCommand(gateway),
            ["run", "/bin/sh", "-c", script],
            scope.Error);

        Assert.Equal(0, exit);
        Assert.Equal(string.Empty, scope.ErrorText);
        Assert.Equal(priorId, Environment.GetEnvironmentVariable("FREEAGENT_CLIENT_ID"));
        Assert.Equal(priorSecret, Environment.GetEnvironmentVariable("FREEAGENT_CLIENT_SECRET"));
        Assert.Equal(cwdBeforeRun, Directory.GetCurrentDirectory());
    }

    [Fact]
    public async Task ExecuteAsync_ChildExitsThree_ReturnsThree()
    {
        var gateway = CreateSuccessfulTwoSecretGateway("a", "b");
        await using var scope = await RunInDirectoryWithManifestAsync(CanonicalManifest);

        var exit = await ExecuteAsync(
            CreateCommand(gateway),
            ["run", "/bin/sh", "-c", "exit 3"],
            scope.Error);

        Assert.Equal(3, exit);
        Assert.Equal(string.Empty, scope.ErrorText);
    }

    [Fact]
    public async Task ExecuteAsync_EmptySecretValue_ChildSeesEmptyText()
    {
        const string manifest = """
            {
              "vault": "mark-dev-secrets",
              "environment": {
                "VAR_A": "empty-one"
              }
            }
            """;

        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "empty-one", CancellationToken)
            .Returns(SecretGatewayReadResult.Ok(string.Empty));

        await using var scope = await RunInDirectoryWithManifestAsync(manifest);
        var exit = await ExecuteAsync(
            CreateCommand(gateway),
            ["run", "/bin/sh", "-c", "test -z \"$VAR_A\""],
            scope.Error);

        Assert.Equal(0, exit);
    }

    [Fact]
    public async Task ExecuteAsync_TwoEnvironmentNamesOneSecret_BothReceiveSameValue()
    {
        const string sharedValue = "shared-secret-text";
        const string manifest = """
            {
              "vault": "mark-dev-secrets",
              "environment": {
                "VAR_A": "shared-secret",
                "VAR_B": "shared-secret"
              }
            }
            """;

        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "shared-secret", CancellationToken)
            .Returns(SecretGatewayReadResult.Ok(sharedValue));

        await using var scope = await RunInDirectoryWithManifestAsync(manifest);
        var script =
            "test \"$VAR_A\" = '" + sharedValue + "' && test \"$VAR_B\" = '" + sharedValue + "'";

        var exit = await ExecuteAsync(CreateCommand(gateway), ["run", "/bin/sh", "-c", script], scope.Error);

        Assert.Equal(0, exit);
        await gateway.Received(1).ReadCurrentValueAsync(Vault, "shared-secret", CancellationToken);
    }

    [Fact]
    public async Task ExecuteAsync_PreExistingShellValue_UnchangedAfterChildSeesSecretValue()
    {
        const string name = "FREEAGENT_CLIENT_ID";
        const string shellValue = "shell-original-value";
        const string secretValue = "vault-current-value";

        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "freeagent-sandbox-client-id", CancellationToken)
            .Returns(SecretGatewayReadResult.Ok(secretValue));
        gateway.ReadCurrentValueAsync(Vault, "freeagent-sandbox-client-secret", CancellationToken)
            .Returns(SecretGatewayReadResult.Ok("other"));

        var prior = Environment.GetEnvironmentVariable(name);
        try
        {
            Environment.SetEnvironmentVariable(name, shellValue);
            await using var scope = await RunInDirectoryWithManifestAsync(CanonicalManifest);

            var script = "test \"$FREEAGENT_CLIENT_ID\" = '" + secretValue + "'";
            var exit = await ExecuteAsync(CreateCommand(gateway), ["run", "/bin/sh", "-c", script], scope.Error);

            Assert.Equal(0, exit);
            Assert.Equal(shellValue, Environment.GetEnvironmentVariable(name));
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, prior);
        }
    }

    [Fact]
    public async Task ExecuteAsync_ProgramArguments_PassThroughInOrderWithoutShellInterpretation()
    {
        var gateway = CreateSuccessfulTwoSecretGateway("a", "b");
        await using var scope = await RunInDirectoryWithManifestAsync(CanonicalManifest);

        var exit = await ExecuteAsync(
            CreateCommand(gateway),
            ["run", "/bin/sh", "-c", "[ \"$1\" = 'has space' ] && [ \"$2\" = 'has|pipe' ]", "_", "has space", "has|pipe"],
            scope.Error);

        Assert.Equal(0, exit);
    }

    [Fact]
    public async Task ExecuteAsync_MissingExecutableAfterRead_ReturnsStartFailedWithoutSentinel()
    {
        const string program = "/solo-vault/no/executable-7f1a9c";
        var gateway = CreateSuccessfulTwoSecretGateway(ValueSentinel, "other");
        await using var scope = await RunInDirectoryWithManifestAsync(CanonicalManifest);

        var exit = await ExecuteAsync(
            CreateCommand(gateway),
            ["run", program],
            scope.Error);

        Assert.Equal(1, exit);
        Assert.Equal(ChildRunMessages.StartFailed(program), scope.ErrorText);
        Assert.DoesNotContain(ValueSentinel, scope.ErrorText);
    }

    [Fact]
    public void SvRunReference_ContainsFr013ExposureStatement()
    {
        var repoRoot = FindRepoRoot();
        var path = Path.Combine(repoRoot, "docs", "reference", "sv-run.md");
        Assert.True(File.Exists(path));
        var text = File.ReadAllText(path);

        Assert.Contains("only in the program environment", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("inspect", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("short-lived", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secure storage", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("shell", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("does not keep", text, StringComparison.OrdinalIgnoreCase);
    }

    private static IRequiredSecretGateway CreateSuccessfulTwoSecretGateway(string id, string secret)
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "freeagent-sandbox-client-id", CancellationToken)
            .Returns(SecretGatewayReadResult.Ok(id));
        gateway.ReadCurrentValueAsync(Vault, "freeagent-sandbox-client-secret", CancellationToken)
            .Returns(SecretGatewayReadResult.Ok(secret));
        return gateway;
    }

    private static RunCommand CreateCommand(IRequiredSecretGateway gateway) =>
        new(new RepositoryManifestReader(), new RequiredSecretReader(gateway), new ChildProcessHost());

    private static async Task AssertFailureAsync(
        IReadOnlyList<string>? words,
        string expectedMessage,
        bool gatewayMustNotRun,
        bool manifestRequired)
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        var error = new StringWriter();
        var command = CreateCommand(gateway);

        if (manifestRequired)
        {
            await using var scope = await RunInDirectoryWithManifestAsync(CanonicalManifest);
            command = CreateCommand(gateway);
            error = scope.Error;
        }

        var exit = await ExecuteAsync(command, words, error);

        Assert.Equal(1, exit);
        Assert.Equal(expectedMessage, error.ToString().TrimEnd());
        if (gatewayMustNotRun)
        {
            await gateway.DidNotReceive().PrepareSignInAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        }
    }

    private static async Task<int> ExecuteAsync(RunCommand command, IReadOnlyList<string>? words, StringWriter error)
    {
        return await command.ExecuteAsync(words, error, CancellationToken);
    }

    private static async Task<DirectoryScope> RunInEmptyDirectoryAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), "solo-vault-run-empty-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return await DirectoryScope.CreateAsync(root, CancellationToken);
    }

    private static async Task<DirectoryScope> RunInDirectoryWithManifestAsync(string json)
    {
        var root = Path.Combine(Path.GetTempPath(), "solo-vault-run-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        await File.WriteAllTextAsync(
            Path.Combine(root, RepositoryManifestReader.FileName),
            json,
            Encoding.UTF8,
            CancellationToken);

        var outcome = await ManifestTestHelpers.Reader.ReadAsync(root, CancellationToken);
        var diagnosticMessage = outcome.Diagnostic?.Message;

        return await DirectoryScope.CreateAsync(root, CancellationToken, diagnosticMessage);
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

    private sealed class DirectoryScope : IAsyncDisposable
    {
        private readonly string _root;
        private readonly string _priorDirectory;

        private DirectoryScope(string root, string priorDirectory, string? diagnosticMessage, StringWriter error)
        {
            _root = root;
            _priorDirectory = priorDirectory;
            DiagnosticMessage = diagnosticMessage;
            Error = error;
        }

        public string? DiagnosticMessage { get; }

        public StringWriter Error { get; }

        public string ErrorText => Error.ToString().TrimEnd();

        public static async Task<DirectoryScope> CreateAsync(
            string root,
            CancellationToken cancellationToken,
            string? diagnosticMessage = null)
        {
            var prior = Directory.GetCurrentDirectory();
            Directory.SetCurrentDirectory(root);
            await Task.CompletedTask;
            return new DirectoryScope(root, prior, diagnosticMessage, new StringWriter());
        }

        public ValueTask DisposeAsync()
        {
            Directory.SetCurrentDirectory(_priorDirectory);
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, recursive: true);
            }

            return ValueTask.CompletedTask;
        }
    }
}
