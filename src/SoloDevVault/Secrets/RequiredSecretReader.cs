using SoloDevVault.Manifest;

namespace SoloDevVault.Secrets;

/// <summary>
/// Reads the current values of named secrets in one vault using the developer's Azure CLI sign-in.
/// </summary>
public sealed class RequiredSecretReader
{
    private readonly IRequiredSecretGateway? _injectedGateway;

    /// <summary>
    /// Creates a reader that uses the Azure CLI credential and Key Vault secret client.
    /// </summary>
    public RequiredSecretReader()
    {
    }

    /// <summary>
    /// Creates a reader that uses the supplied gateway. For unit tests only.
    /// </summary>
    internal RequiredSecretReader(IRequiredSecretGateway gateway)
    {
        ArgumentNullException.ThrowIfNull(gateway);
        _injectedGateway = gateway;
    }

    /// <summary>
    /// Reads the current value of each named secret in request order.
    /// </summary>
    /// <param name="vaultName">Short vault name.</param>
    /// <param name="secretNames">Ordered secret names; at least one required after name checks.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Succeeded with one value per requested name, or failed with no values.</returns>
    public async Task<SecretReadOutcome> ReadAsync(
        string? vaultName,
        IReadOnlyList<string>? secretNames,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var nameFailure = ValidateNames(vaultName, secretNames);
        if (nameFailure is not null)
        {
            return SecretReadOutcome.Failed(nameFailure);
        }

        var vault = vaultName!;
        var names = secretNames!;

        if (_injectedGateway is not null)
        {
            return await ReadWithGatewayAsync(_injectedGateway, vault, names, cancellationToken);
        }

        var productionGateway = new AzureCliSecretGateway();
        await using (productionGateway.ConfigureAwait(false))
        {
            return await ReadWithGatewayAsync(productionGateway, vault, names, cancellationToken);
        }
    }

    private static SecretReadFailure? ValidateNames(string? vaultName, IReadOnlyList<string>? secretNames)
    {
        if (vaultName is null
            || vaultName.Length == 0
            || !ManifestNameValidator.IsValidVaultName(vaultName))
        {
            return new SecretReadFailure(
                SecretReadFailureKind.VaultName,
                SecretReadMessages.VaultNameCheck);
        }

        if (secretNames is null || secretNames.Count == 0)
        {
            return new SecretReadFailure(
                SecretReadFailureKind.NoSecretNames,
                SecretReadMessages.NoSecretNamesCheck);
        }

        foreach (var secretName in secretNames)
        {
            if (secretName is null
                || secretName.Length == 0
                || !ManifestNameValidator.IsValidSecretName(secretName))
            {
                return new SecretReadFailure(
                    SecretReadFailureKind.SecretName,
                    SecretReadMessages.SecretNameCheck);
            }
        }

        return null;
    }

    private static async Task<SecretReadOutcome> ReadWithGatewayAsync(
        IRequiredSecretGateway gateway,
        string vaultName,
        IReadOnlyList<string> secretNames,
        CancellationToken cancellationToken)
    {
        var prepareFailure = await gateway.PrepareSignInAsync(vaultName, cancellationToken).ConfigureAwait(false);
        if (prepareFailure is SecretGatewayFailure pf)
        {
            return SecretReadOutcome.Failed(ToReadFailure(pf, vaultName, secretName: null));
        }

        var valuesByName = new Dictionary<string, string>(StringComparer.Ordinal);
        var results = new List<CurrentSecretValue>(secretNames.Count);

        foreach (var requestedName in secretNames)
        {
            if (!valuesByName.TryGetValue(requestedName, out var currentValue))
            {
                var read = await gateway
                    .ReadCurrentValueAsync(vaultName, requestedName, cancellationToken)
                    .ConfigureAwait(false);

                if (!read.Succeeded)
                {
                    var failure = read.Failure!.Value;
                    return SecretReadOutcome.Failed(ToReadFailure(failure, vaultName, requestedName));
                }

                currentValue = read.Value;
                valuesByName[requestedName] = currentValue;
            }

            results.Add(new CurrentSecretValue(requestedName, currentValue));
        }

        return SecretReadOutcome.Succeeded(results);
    }

    private static SecretReadFailure ToReadFailure(
        SecretGatewayFailure failure,
        string vaultName,
        string? secretName)
    {
        var duringNamedRead = failure.DuringNamedRead;
        var includeVault = failure.Kind is not (
            SecretReadFailureKind.VaultName
            or SecretReadFailureKind.NoSecretNames
            or SecretReadFailureKind.SecretName);

        var includeSecret = duringNamedRead
            && secretName is not null
            && failure.Kind is not (
                SecretReadFailureKind.VaultName
                or SecretReadFailureKind.NoSecretNames
                or SecretReadFailureKind.SecretName);

        var message = SecretReadMessages.MessageFor(
            failure.Kind,
            vaultName,
            secretName,
            duringNamedRead);

        return new SecretReadFailure(
            failure.Kind,
            message,
            includeVault ? vaultName : null,
            includeSecret ? secretName : null);
    }
}
