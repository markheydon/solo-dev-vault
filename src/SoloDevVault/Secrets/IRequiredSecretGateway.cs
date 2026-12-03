namespace SoloDevVault.Secrets;

/// <summary>
/// Azure boundary for preparing developer sign-in and reading one current secret value.
/// </summary>
internal interface IRequiredSecretGateway : IAsyncDisposable
{
    /// <summary>
    /// Prepares sign-in for the named vault. Returns a failure kind when sign-in or vault host setup cannot continue.
    /// </summary>
    Task<SecretGatewayFailure?> PrepareSignInAsync(string vaultName, CancellationToken cancellationToken);

    /// <summary>
    /// Reads the current value of one secret. Returns success with the vault text or a classified failure.
    /// </summary>
    Task<SecretGatewayReadResult> ReadCurrentValueAsync(
        string vaultName,
        string secretName,
        CancellationToken cancellationToken);
}

/// <summary>Gateway-side failure before or during a named read.</summary>
internal readonly record struct SecretGatewayFailure(SecretReadFailureKind Kind, bool DuringNamedRead);

/// <summary>Result of one gateway read attempt.</summary>
internal readonly record struct SecretGatewayReadResult(
    bool Succeeded,
    string Value,
    SecretGatewayFailure? Failure)
{
    internal static SecretGatewayReadResult Ok(string value) => new(true, value, null);

    internal static SecretGatewayReadResult Fail(SecretGatewayFailure failure) =>
        new(false, string.Empty, failure);
}
