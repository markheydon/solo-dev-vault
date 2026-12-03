using System.Net;
using Azure;
using SoloDevVault.Secrets;

namespace SoloDevVault.Tests.Secrets;

public sealed class AzureCliSecretGatewayTests
{
    [Fact]
    public void ToPrepareSignInFailure_UnauthorizedRequest_ReturnsNotSignedInBeforeNamedRead()
    {
        var ex = new RequestFailedException(401, "ignored", "Unauthorized", null);

        var failure = AzureCliSecretGateway.ToPrepareSignInFailure(ex);

        Assert.Equal(SecretReadFailureKind.NotSignedIn, failure.Kind);
        Assert.False(failure.DuringNamedRead);
    }

    [Fact]
    public void ToPrepareSignInFailure_HttpRequestException_ReturnsUnreadableBeforeNamedRead()
    {
        var ex = new HttpRequestException("ignored");

        var failure = AzureCliSecretGateway.ToPrepareSignInFailure(ex);

        Assert.Equal(SecretReadFailureKind.Unreadable, failure.Kind);
        Assert.False(failure.DuringNamedRead);
    }

    [Fact]
    public void ToPrepareSignInFailure_UnclassifiedSdkFailure_ReturnsUnreadableBeforeNamedRead()
    {
        var ex = new RequestFailedException(503, "ignored", "ServiceUnavailable", null);

        var failure = AzureCliSecretGateway.ToPrepareSignInFailure(ex);

        Assert.Equal(SecretReadFailureKind.Unreadable, failure.Kind);
        Assert.False(failure.DuringNamedRead);
    }

    [Theory]
    [InlineData("""{"suffixes":{"keyvaultDns":".vault.azure.net"}}""")]
    [InlineData("""{"suffixes":{"keyVaultDns":".vault.azure.net"}}""")]
    public void TryGetKeyVaultSuffixFromCloudJson_AcceptsAzCliPropertyCasing(string json)
    {
        var suffix = AzureCliSecretGateway.TryGetKeyVaultSuffixFromCloudJson(json);

        Assert.Equal(".vault.azure.net", suffix);
    }
}
