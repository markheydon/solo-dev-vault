using System.Net;
using Azure;
using SoloDevVault.Secrets;

namespace SoloDevVault.Tests.Secrets;

public sealed class SecretFailureClassifierTests
{
    [Fact]
    public void ClassifyRequestFailed_401_ReturnsNotSignedIn()
    {
        var ex = new RequestFailedException(401, "ignored", "Unauthorized", null);
        Assert.Equal(SecretReadFailureKind.NotSignedIn, SecretFailureClassifier.ClassifyRequestFailed(ex));
    }

    [Fact]
    public void ClassifyRequestFailed_404SecretNotFound_ReturnsNoCurrentValue()
    {
        var ex = new RequestFailedException(404, "ignored", "SecretNotFound", null);
        Assert.Equal(SecretReadFailureKind.NoCurrentValue, SecretFailureClassifier.ClassifyRequestFailed(ex));
    }

    [Fact]
    public void ClassifyRequestFailed_SecretDisabledErrorCode_ReturnsNoCurrentValue()
    {
        var ex = new RequestFailedException(403, "ignored", "SecretDisabled", null);
        Assert.Equal(SecretReadFailureKind.NoCurrentValue, SecretFailureClassifier.ClassifyRequestFailed(ex));
    }

    [Fact]
    public void ClassifyRequestFailed_ForbiddenWithAccessDeniedInner_ReturnsNotAllowed()
    {
        Assert.Equal(
            SecretReadFailureKind.NotAllowed,
            SecretFailureClassifier.ClassifyRequestFailed(403, "Forbidden", "AccessDenied"));
    }

    [Fact]
    public void ClassifyRequestFailed_ForbiddenWithSecretDisabledInner_ReturnsNoCurrentValue()
    {
        Assert.Equal(
            SecretReadFailureKind.NoCurrentValue,
            SecretFailureClassifier.ClassifyRequestFailed(403, "Forbidden", "SecretDisabled"));
    }

    [Fact]
    public void ClassifyRequestFailed_VaultNotFound_ReturnsVaultUnreachable()
    {
        var ex = new RequestFailedException(404, "ignored", "VaultNotFound", null);
        Assert.Equal(SecretReadFailureKind.VaultUnreachable, SecretFailureClassifier.ClassifyRequestFailed(ex));
    }

    [Fact]
    public void ClassifyRequestFailed_Plain403_ReturnsUnreadable()
    {
        var ex = new RequestFailedException(403, "ignored", "Forbidden", null);
        Assert.Equal(SecretReadFailureKind.Unreadable, SecretFailureClassifier.ClassifyRequestFailed(ex));
    }

    [Fact]
    public void Classify_HttpRequestException_ReturnsVaultUnreachable()
    {
        Assert.Equal(SecretReadFailureKind.VaultUnreachable, SecretFailureClassifier.Classify(new HttpRequestException()));
    }

    [Fact]
    public void Classify_429_ReturnsUnreadable()
    {
        var ex = new RequestFailedException(429, "ignored", "TooManyRequests", null);
        Assert.Equal(SecretReadFailureKind.Unreadable, SecretFailureClassifier.ClassifyRequestFailed(ex));
    }
}
