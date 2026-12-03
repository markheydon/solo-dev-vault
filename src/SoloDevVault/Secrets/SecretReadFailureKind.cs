namespace SoloDevVault.Secrets;

/// <summary>
/// Closed set of failure causes for a required-secret read. Names align with the read diagnostics contract.
/// </summary>
public enum SecretReadFailureKind
{
    /// <summary>The vault name failed the naming rules.</summary>
    VaultName,

    /// <summary>No secret names were supplied.</summary>
    NoSecretNames,

    /// <summary>A secret name failed the naming rules.</summary>
    SecretName,

    /// <summary>The developer is not signed in for local Azure work.</summary>
    NotSignedIn,

    /// <summary>The identity may not read the named secret.</summary>
    NotAllowed,

    /// <summary>The platform indicates the secret has no current value.</summary>
    NoCurrentValue,

    /// <summary>The platform indicates the vault cannot be reached or does not exist.</summary>
    VaultUnreachable,

    /// <summary>The read failed without a more specific platform cause.</summary>
    Unreadable,
}
