namespace SoloDevVault.Secrets;

/// <summary>
/// A completed read that returned no values, with a fixed diagnostic message.
/// </summary>
/// <param name="Kind">The failure cause.</param>
/// <param name="Message">The fixed sentence for <paramref name="Kind"/>; no platform text.</param>
/// <param name="VaultName">The vault name when it passed the name check; otherwise null.</param>
/// <param name="SecretName">The secret name when it passed the name check and a named read failed; otherwise null.</param>
public sealed record SecretReadFailure(
    SecretReadFailureKind Kind,
    string Message,
    string? VaultName = null,
    string? SecretName = null);
