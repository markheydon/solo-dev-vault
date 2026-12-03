using NSubstitute;
using SoloDevVault.Secrets;

namespace SoloDevVault.Tests.Secrets;

public sealed class RequiredSecretReaderTests
{
    private const string Vault = "markdevsecrets";
    private static readonly CancellationToken CancellationToken = TestContext.Current.CancellationToken;

    [Fact]
    public async Task ReadAsync_TwoLegalNames_ReturnsValuesInOrder()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "alpha", CancellationToken)
            .Returns(SecretGatewayReadResult.Ok("value-a"));
        gateway.ReadCurrentValueAsync(Vault, "beta", CancellationToken)
            .Returns(SecretGatewayReadResult.Ok("value-b"));

        var reader = new RequiredSecretReader(gateway);
        var outcome = await reader.ReadAsync(Vault, ["alpha", "beta"], CancellationToken);

        Assert.Equal(SecretReadOutcomeKind.Succeeded, outcome.Kind);
        Assert.NotNull(outcome.Values);
        Assert.Equal(2, outcome.Values.Count);
        Assert.Equal("alpha", outcome.Values[0].Name);
        Assert.Equal("value-a", outcome.Values[0].Value);
        Assert.Equal("beta", outcome.Values[1].Name);
        Assert.Equal("value-b", outcome.Values[1].Value);
    }

    [Fact]
    public async Task ReadAsync_DuplicateName_ReturnsTwiceAndGatewayCalledOncePerDistinctName()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "shared", CancellationToken)
            .Returns(SecretGatewayReadResult.Ok("once"));

        var reader = new RequiredSecretReader(gateway);
        var outcome = await reader.ReadAsync(Vault, ["shared", "shared"], CancellationToken);

        Assert.Equal(SecretReadOutcomeKind.Succeeded, outcome.Kind);
        Assert.Equal(2, outcome.Values!.Count);
        Assert.Equal("once", outcome.Values[0].Value);
        Assert.Equal("once", outcome.Values[1].Value);
        await gateway.Received(1).ReadCurrentValueAsync(Vault, "shared", CancellationToken);
    }

    [Fact]
    public async Task ReadAsync_EmptySecretValue_ReturnsUnchanged()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "empty", CancellationToken)
            .Returns(SecretGatewayReadResult.Ok(string.Empty));

        var reader = new RequiredSecretReader(gateway);
        var outcome = await reader.ReadAsync(Vault, ["empty"], CancellationToken);

        Assert.Equal(SecretReadOutcomeKind.Succeeded, outcome.Kind);
        Assert.Equal(string.Empty, outcome.Values![0].Value);
    }

    [Fact]
    public async Task ReadAsync_MultilineValue_ReturnsUnchanged()
    {
        const string multiline = "line-one\nline-two";
        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "multi", CancellationToken)
            .Returns(SecretGatewayReadResult.Ok(multiline));

        var reader = new RequiredSecretReader(gateway);
        var outcome = await reader.ReadAsync(Vault, ["multi"], CancellationToken);

        Assert.Equal(multiline, outcome.Values![0].Value);
    }

    [Fact]
    public void CurrentSecretValue_ToString_DoesNotContainValue()
    {
        var current = new CurrentSecretValue("name", "super-secret-value");
        var text = current.ToString();
        Assert.Equal("CurrentSecretValue", text);
        Assert.DoesNotContain("super-secret-value", text);
        Assert.DoesNotContain("name", text);
    }

    [Fact]
    public async Task ReadAsync_DistinctNames_GatewayCalledInFirstSeenOrder()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Arg.Any<string>(), Arg.Any<string>(), CancellationToken)
            .Returns(call => SecretGatewayReadResult.Ok(call.ArgAt<string>(1)));

        var reader = new RequiredSecretReader(gateway);
        await reader.ReadAsync(Vault, ["first", "second", "first"], CancellationToken);

        Received.InOrder(() =>
        {
            gateway.ReadCurrentValueAsync(Vault, "first", CancellationToken);
            gateway.ReadCurrentValueAsync(Vault, "second", CancellationToken);
        });
        await gateway.Received(1).ReadCurrentValueAsync(Vault, "first", CancellationToken);
        await gateway.Received(1).ReadCurrentValueAsync(Vault, "second", CancellationToken);
    }

    [Fact]
    public async Task ReadAsync_IllegalVaultName_FailsWithoutGateway()
    {
        const string sentinel = "illegal-vault-sentinel-xyz";
        var gateway = Substitute.For<IRequiredSecretGateway>();
        var reader = new RequiredSecretReader(gateway);

        var outcome = await reader.ReadAsync(sentinel, ["ok"], CancellationToken);

        Assert.Equal(SecretReadOutcomeKind.Failed, outcome.Kind);
        Assert.Equal(SecretReadFailureKind.VaultName, outcome.Failure!.Kind);
        Assert.Equal(SecretReadMessages.VaultNameCheck, outcome.Failure.Message);
        Assert.Null(outcome.Failure.VaultName);
        Assert.Null(outcome.Failure.SecretName);
        Assert.DoesNotContain(sentinel, outcome.Failure.Message);
        await gateway.DidNotReceive().PrepareSignInAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReadAsync_EmptySecretList_FailsWithoutGateway()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        var reader = new RequiredSecretReader(gateway);

        var outcome = await reader.ReadAsync(Vault, [], CancellationToken);

        Assert.Equal(SecretReadFailureKind.NoSecretNames, outcome.Failure!.Kind);
        Assert.Equal(SecretReadMessages.NoSecretNamesCheck, outcome.Failure.Message);
        await gateway.DidNotReceive().PrepareSignInAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReadAsync_IllegalSecretName_FailsWithoutGateway()
    {
        const string sentinel = "bad_secret_sentinel";
        var gateway = Substitute.For<IRequiredSecretGateway>();
        var reader = new RequiredSecretReader(gateway);

        var outcome = await reader.ReadAsync(Vault, [sentinel], CancellationToken);

        Assert.Equal(SecretReadFailureKind.SecretName, outcome.Failure!.Kind);
        Assert.DoesNotContain(sentinel, outcome.Failure.Message);
        await gateway.DidNotReceive().PrepareSignInAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReadAsync_BothVaultAndSecretIllegal_VaultNameWins()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        var reader = new RequiredSecretReader(gateway);

        var outcome = await reader.ReadAsync("!!!", ["bad_name"], CancellationToken);

        Assert.Equal(SecretReadFailureKind.VaultName, outcome.Failure!.Kind);
    }

    [Fact]
    public async Task ReadAsync_NotSignedInBeforeRead_ReturnsNoValues()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns(
            new SecretGatewayFailure(SecretReadFailureKind.NotSignedIn, DuringNamedRead: false));

        var reader = new RequiredSecretReader(gateway);
        var outcome = await reader.ReadAsync(Vault, ["alpha"], CancellationToken);

        Assert.Equal(SecretReadOutcomeKind.Failed, outcome.Kind);
        Assert.Null(outcome.Values);
        Assert.Equal(SecretReadFailureKind.NotSignedIn, outcome.Failure!.Kind);
        Assert.Equal(SecretReadMessages.NotSignedInBeforeRead(Vault), outcome.Failure.Message);
        Assert.Equal(Vault, outcome.Failure.VaultName);
        Assert.Null(outcome.Failure.SecretName);
    }

    [Fact]
    public async Task ReadAsync_UnreadableBeforeRead_ReturnsNoValues()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns(
            new SecretGatewayFailure(SecretReadFailureKind.Unreadable, DuringNamedRead: false));

        var reader = new RequiredSecretReader(gateway);
        var outcome = await reader.ReadAsync(Vault, ["alpha"], CancellationToken);

        Assert.Equal(SecretReadOutcomeKind.Failed, outcome.Kind);
        Assert.Null(outcome.Values);
        Assert.Equal(SecretReadFailureKind.Unreadable, outcome.Failure!.Kind);
        Assert.Equal(SecretReadMessages.UnreadableBeforeRead(Vault), outcome.Failure.Message);
        Assert.Equal(Vault, outcome.Failure.VaultName);
        Assert.Null(outcome.Failure.SecretName);
    }

    [Fact]
    public async Task ReadAsync_SecondSecretFails_ReturnsNoValues()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "good", CancellationToken)
            .Returns(SecretGatewayReadResult.Ok("v"));
        gateway.ReadCurrentValueAsync(Vault, "bad", CancellationToken)
            .Returns(SecretGatewayReadResult.Fail(
                new SecretGatewayFailure(SecretReadFailureKind.NotAllowed, DuringNamedRead: true)));

        var reader = new RequiredSecretReader(gateway);
        var outcome = await reader.ReadAsync(Vault, ["good", "bad"], CancellationToken);

        Assert.Equal(SecretReadOutcomeKind.Failed, outcome.Kind);
        Assert.Null(outcome.Values);
        Assert.Equal(SecretReadFailureKind.NotAllowed, outcome.Failure!.Kind);
        Assert.Equal(Vault, outcome.Failure.VaultName);
        Assert.Equal("bad", outcome.Failure.SecretName);
        Assert.Equal(SecretReadMessages.NotAllowed(Vault, "bad"), outcome.Failure.Message);
    }

    [Fact]
    public async Task ReadAsync_SecretNotFound_UsesNoCurrentValueMessage()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "missing", CancellationToken)
            .Returns(SecretGatewayReadResult.Fail(
                new SecretGatewayFailure(SecretReadFailureKind.NoCurrentValue, DuringNamedRead: true)));

        var reader = new RequiredSecretReader(gateway);
        var outcome = await reader.ReadAsync(Vault, ["missing"], CancellationToken);

        Assert.Equal(SecretReadFailureKind.NoCurrentValue, outcome.Failure!.Kind);
        Assert.Equal(SecretReadMessages.NoCurrentValue(Vault, "missing"), outcome.Failure.Message);
    }

    [Fact]
    public async Task ReadAsync_PlainForbidden_UsesUnreadableMessage()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "x", CancellationToken)
            .Returns(SecretGatewayReadResult.Fail(
                new SecretGatewayFailure(SecretReadFailureKind.Unreadable, DuringNamedRead: true)));

        var reader = new RequiredSecretReader(gateway);
        var outcome = await reader.ReadAsync(Vault, ["x"], CancellationToken);

        Assert.Equal(SecretReadFailureKind.Unreadable, outcome.Failure!.Kind);
        Assert.Equal(SecretReadMessages.UnreadableDuringRead(Vault, "x"), outcome.Failure.Message);
    }

    [Fact]
    public async Task ReadAsync_VaultUnreachable_UsesUnreachableMessage()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "x", CancellationToken)
            .Returns(SecretGatewayReadResult.Fail(
                new SecretGatewayFailure(SecretReadFailureKind.VaultUnreachable, DuringNamedRead: true)));

        var reader = new RequiredSecretReader(gateway);
        var outcome = await reader.ReadAsync(Vault, ["x"], CancellationToken);

        Assert.Equal(SecretReadFailureKind.VaultUnreachable, outcome.Failure!.Kind);
        Assert.Equal(SecretReadMessages.VaultUnreachableDuringRead(Vault, "x"), outcome.Failure.Message);
    }

    [Fact]
    public async Task ReadAsync_NotAllowed_UsesNotAllowedMessage()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        gateway.PrepareSignInAsync(Vault, CancellationToken).Returns((SecretGatewayFailure?)null);
        gateway.ReadCurrentValueAsync(Vault, "denied", CancellationToken)
            .Returns(SecretGatewayReadResult.Fail(
                new SecretGatewayFailure(SecretReadFailureKind.NotAllowed, DuringNamedRead: true)));

        var reader = new RequiredSecretReader(gateway);
        var outcome = await reader.ReadAsync(Vault, ["denied"], CancellationToken);

        Assert.Equal(SecretReadMessages.NotAllowed(Vault, "denied"), outcome.Failure!.Message);
    }

    [Fact]
    public async Task ReadAsync_Cancelled_ThrowsOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var gateway = Substitute.For<IRequiredSecretGateway>();
        var reader = new RequiredSecretReader(gateway);

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            reader.ReadAsync(Vault, ["a"], cts.Token));
    }

    [Fact]
    public void ParameterlessConstructor_Exists()
    {
        var reader = new RequiredSecretReader();
        Assert.NotNull(reader);
    }

    [Fact]
    public void InternalConstructor_AcceptsSubstituteGateway()
    {
        var gateway = Substitute.For<IRequiredSecretGateway>();
        var reader = new RequiredSecretReader(gateway);
        Assert.NotNull(reader);
    }
}
