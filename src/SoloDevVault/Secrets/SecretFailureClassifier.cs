using System.Net;
using System.Text.Json;
using Azure;

namespace SoloDevVault.Secrets;

internal static class SecretFailureClassifier
{
    private static readonly HashSet<string> ForbiddenInnerCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "AccessDenied",
        "ForbiddenByRbac",
        "ForbiddenByPolicy",
        "ForbiddenByFirewall",
    };

    internal static SecretReadFailureKind Classify(Exception exception)
    {
        if (exception is OperationCanceledException)
        {
            throw exception;
        }

        if (exception is HttpRequestException)
        {
            return SecretReadFailureKind.VaultUnreachable;
        }

        if (exception is RequestFailedException requestFailed)
        {
            return ClassifyRequestFailed(requestFailed);
        }

        return SecretReadFailureKind.Unreadable;
    }

    internal static SecretReadFailureKind ClassifyRequestFailed(RequestFailedException exception)
    {
        var errorCode = exception.ErrorCode ?? string.Empty;
        var innerCode = TryGetForbiddenInnerCode(exception);
        return ClassifyRequestFailed(exception.Status, errorCode, innerCode);
    }

    internal static SecretReadFailureKind ClassifyRequestFailed(
        int status,
        string errorCode,
        string? forbiddenInnerCode)
    {
        if (status == (int)HttpStatusCode.Unauthorized)
        {
            return SecretReadFailureKind.NotSignedIn;
        }

        if (status == (int)HttpStatusCode.NotFound
            && string.Equals(errorCode, "SecretNotFound", StringComparison.OrdinalIgnoreCase))
        {
            return SecretReadFailureKind.NoCurrentValue;
        }

        if (string.Equals(errorCode, "SecretDisabled", StringComparison.OrdinalIgnoreCase))
        {
            return SecretReadFailureKind.NoCurrentValue;
        }

        if (forbiddenInnerCode is not null)
        {
            if (string.Equals(forbiddenInnerCode, "SecretDisabled", StringComparison.OrdinalIgnoreCase))
            {
                return SecretReadFailureKind.NoCurrentValue;
            }

            if (ForbiddenInnerCodes.Contains(forbiddenInnerCode))
            {
                return SecretReadFailureKind.NotAllowed;
            }
        }

        if (string.Equals(errorCode, "VaultNotFound", StringComparison.OrdinalIgnoreCase)
            || string.Equals(forbiddenInnerCode, "VaultNotFound", StringComparison.OrdinalIgnoreCase))
        {
            return SecretReadFailureKind.VaultUnreachable;
        }

        if (ForbiddenInnerCodes.Contains(errorCode))
        {
            return SecretReadFailureKind.NotAllowed;
        }

        return SecretReadFailureKind.Unreadable;
    }

    internal static string? TryGetForbiddenInnerCode(RequestFailedException exception)
    {
        if (!string.Equals(exception.ErrorCode, "Forbidden", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var response = exception.GetRawResponse();
        if (response is null || response.Content.IsEmpty)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(response.Content);
            if (document.RootElement.TryGetProperty("error", out var error)
                && error.TryGetProperty("innererror", out var innerError)
                && innerError.TryGetProperty("code", out var codeElement)
                && codeElement.ValueKind == JsonValueKind.String)
            {
                return codeElement.GetString();
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }
}
