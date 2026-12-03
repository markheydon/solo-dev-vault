using System.Text;
using SoloDevVault.Run;

namespace SoloDevVault.Tests.Run;

public sealed class SvEntryTests
{
    private static readonly CancellationToken CancellationToken = TestContext.Current.CancellationToken;

    private const string VaultSentinel = "mark-dev-secrets";
    private const string SecretSentinel = "freeagent-sandbox-client-secret";

    [Fact]
    public async Task ExecuteAsync_NoWords_ReturnsOneWithBareHintWithoutRunDelegate()
    {
        var (exit, output, error, runCalled) = await InvokeAsync([]);

        Assert.Equal(1, exit);
        Assert.Equal(SvEntry.BareInvocationMessage, error);
        Assert.Empty(output);
        Assert.False(runCalled);
    }

    [Fact]
    public async Task ExecuteAsync_NullArguments_ReturnsOneWithBareHint()
    {
        var (exit, _, error, runCalled) = await InvokeAsync(null);

        Assert.Equal(1, exit);
        Assert.Equal(SvEntry.BareInvocationMessage, error);
        Assert.False(runCalled);
    }

    [Fact]
    public async Task ExecuteAsync_VersionAlone_WritesIdentityAndReturnsZero()
    {
        var (exit, output, error, runCalled) = await InvokeAsync(["--version"], "1.0.0+source");

        Assert.Equal(0, exit);
        Assert.Equal("sv 1.0.0+source", output);
        Assert.Empty(error);
        Assert.False(runCalled);
    }

    [Theory]
    [InlineData("--version", "extra")]
    [InlineData("--help")]
    [InlineData("doctor")]
    public async Task ExecuteAsync_UnknownInvocation_ReturnsOneWithoutRunDelegate(params string[] words)
    {
        var (exit, output, error, runCalled) = await InvokeAsync(words);

        Assert.Equal(1, exit);
        Assert.Equal(SvEntry.UnknownCommandMessage, error);
        Assert.Empty(output);
        Assert.False(runCalled);
    }

    [Fact]
    public async Task ExecuteAsync_Run_DelegatesWithSameWordsAndReturnsDelegateCode()
    {
        var words = new[] { "run", "/bin/true" };
        var (exit, output, error, runCalled) = await InvokeAsync(
            words,
            run: async (arguments, _, _) =>
            {
                Assert.Same(words, arguments);
                await Task.CompletedTask;
                return 42;
            });

        Assert.Equal(42, exit);
        Assert.Empty(output);
        Assert.Empty(error);
        Assert.True(runCalled);
    }

    [Fact]
    public async Task ExecuteAsync_SourceVersionLine_ContainsNoVaultOrSecretName()
    {
        var (exit, output, _, _) = await InvokeAsync(["--version"], "1.0.0+source");

        Assert.Equal(0, exit);
        Assert.DoesNotContain(VaultSentinel, output, StringComparison.Ordinal);
        Assert.DoesNotContain(SecretSentinel, output, StringComparison.Ordinal);
    }

    private static async Task<(int Exit, string Output, string Error, bool RunCalled)> InvokeAsync(
        IReadOnlyList<string>? arguments,
        string releaseIdentity = "9.9.9",
        Func<IReadOnlyList<string>?, TextWriter, CancellationToken, Task<int>>? run = null)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var runCalled = false;
        run ??= (_, _, _) =>
        {
            runCalled = true;
            return Task.FromResult(0);
        };

        var exit = await SvEntry.ExecuteAsync(
            arguments,
            output,
            error,
            releaseIdentity,
            (args, err, token) =>
            {
                runCalled = true;
                return run(args, err, token);
            },
            CancellationToken);

        return (exit, output.ToString().TrimEnd(), error.ToString().TrimEnd(), runCalled);
    }
}
