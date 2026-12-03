using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Azure;
using Azure.Core;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;

namespace SoloDevVault.Secrets;

internal sealed class AzureCliSecretGateway : IRequiredSecretGateway
{
    private static readonly string[] AllowedKeyVaultSuffixes =
    [
        ".vault.azure.net",
        ".vault.usgovcloudapi.net",
        ".vault.azure.cn",
        ".vault.microsoftazure.de",
    ];

    private SecretClient? _client;
    private string? _vaultName;
    private bool _cliStarted;
    private bool _disposed;

    public async Task<SecretGatewayFailure?> PrepareSignInAsync(string vaultName, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_client is not null)
        {
            return null;
        }

        var suffixResult = await TryResolveKeyVaultSuffixAsync(cancellationToken).ConfigureAwait(false);
        if (suffixResult.Failure is SecretGatewayFailure suffixFailure)
        {
            return suffixFailure;
        }

        var suffix = suffixResult.Suffix!;
        var vaultUri = new Uri($"https://{vaultName}{suffix}/");
        var scopeHost = suffix.TrimStart('.');
        var tokenRequestContext = new TokenRequestContext([$"https://{scopeHost}/.default"]);

        var credential = new AzureCliCredential();
        try
        {
            await credential.GetTokenAsync(tokenRequestContext, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (CredentialUnavailableException)
        {
            return new SecretGatewayFailure(SecretReadFailureKind.NotSignedIn, DuringNamedRead: false);
        }
        catch (AuthenticationFailedException)
        {
            return new SecretGatewayFailure(SecretReadFailureKind.NotSignedIn, DuringNamedRead: false);
        }
        catch (Exception ex)
        {
            return ToPrepareSignInFailure(ex);
        }

        _client = new SecretClient(vaultUri, credential);
        _vaultName = vaultName;
        return null;
    }

    public async Task<SecretGatewayReadResult> ReadCurrentValueAsync(
        string vaultName,
        string secretName,
        CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_client is null || !string.Equals(_vaultName, vaultName, StringComparison.Ordinal))
        {
            return SecretGatewayReadResult.Fail(
                new SecretGatewayFailure(SecretReadFailureKind.Unreadable, DuringNamedRead: true));
        }

        try
        {
            var response = await _client
                .GetSecretAsync(secretName, version: null, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            var value = response.Value.Value ?? string.Empty;
            return SecretGatewayReadResult.Ok(value);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is CredentialUnavailableException or AuthenticationFailedException)
        {
            return SecretGatewayReadResult.Fail(
                new SecretGatewayFailure(SecretReadFailureKind.NotSignedIn, DuringNamedRead: true));
        }
        catch (RequestFailedException ex) when (ex.Status == (int)HttpStatusCode.Unauthorized)
        {
            return SecretGatewayReadResult.Fail(
                new SecretGatewayFailure(SecretReadFailureKind.NotSignedIn, DuringNamedRead: true));
        }
        catch (Exception ex)
        {
            var kind = SecretFailureClassifier.Classify(ex);
            return SecretGatewayReadResult.Fail(new SecretGatewayFailure(kind, DuringNamedRead: true));
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _client = null;
        _vaultName = null;
        await Task.CompletedTask.ConfigureAwait(false);
    }

    internal static SecretGatewayFailure ToPrepareSignInFailure(Exception exception)
    {
        if (exception is RequestFailedException requestFailed
            && requestFailed.Status == (int)HttpStatusCode.Unauthorized)
        {
            return new SecretGatewayFailure(SecretReadFailureKind.NotSignedIn, DuringNamedRead: false);
        }

        var kind = SecretFailureClassifier.Classify(exception);
        if (kind == SecretReadFailureKind.VaultUnreachable)
        {
            kind = SecretReadFailureKind.Unreadable;
        }

        return new SecretGatewayFailure(kind, DuringNamedRead: false);
    }

    private async Task<(string? Suffix, SecretGatewayFailure? Failure)> TryResolveKeyVaultSuffixAsync(
        CancellationToken cancellationToken)
    {
        if (!_cliStarted)
        {
            var startFailure = await TryStartAzureCliAsync(cancellationToken).ConfigureAwait(false);
            if (startFailure is not null)
            {
                return (null, startFailure);
            }

            _cliStarted = true;
        }

        var suffix = await ReadKeyVaultSuffixFromCliAsync(cancellationToken).ConfigureAwait(false);
        if (suffix is null)
        {
            return (null, new SecretGatewayFailure(SecretReadFailureKind.Unreadable, DuringNamedRead: false));
        }

        if (!AllowedKeyVaultSuffixes.Contains(suffix, StringComparer.Ordinal))
        {
            return (null, new SecretGatewayFailure(SecretReadFailureKind.Unreadable, DuringNamedRead: false));
        }

        return (suffix, null);
    }

    private static async Task<SecretGatewayFailure?> TryStartAzureCliAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "az",
                    Arguments = "version",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                },
            };

            if (!process.Start())
            {
                return new SecretGatewayFailure(SecretReadFailureKind.NotSignedIn, DuringNamedRead: false);
            }

            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            if (process.ExitCode != 0)
            {
                return new SecretGatewayFailure(SecretReadFailureKind.NotSignedIn, DuringNamedRead: false);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return new SecretGatewayFailure(SecretReadFailureKind.NotSignedIn, DuringNamedRead: false);
        }

        return null;
    }

    private static async Task<string?> ReadKeyVaultSuffixFromCliAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "az",
                    Arguments = "cloud show",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                },
            };

            if (!process.Start())
            {
                return null;
            }

            var output = await process.StandardOutput.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);

            if (process.ExitCode != 0)
            {
                return null;
            }

            return TryGetKeyVaultSuffixFromCloudJson(output);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return null;
        }
    }

    internal static string? TryGetKeyVaultSuffixFromCloudJson(string cloudShowJson)
    {
        try
        {
            using var document = JsonDocument.Parse(cloudShowJson);
            if (!document.RootElement.TryGetProperty("suffixes", out var suffixes)
                || !TryGetKeyVaultDnsSuffix(suffixes, out var dns)
                || dns.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            var suffix = dns.GetString();
            if (string.IsNullOrEmpty(suffix))
            {
                return null;
            }

            return suffix.StartsWith('.') ? suffix : "." + suffix;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool TryGetKeyVaultDnsSuffix(JsonElement suffixes, out JsonElement dns)
    {
        if (suffixes.TryGetProperty("keyVaultDns", out dns))
        {
            return true;
        }

        return suffixes.TryGetProperty("keyvaultDns", out dns);
    }
}
