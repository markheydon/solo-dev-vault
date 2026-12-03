namespace SoloDevVault.Manifest;

/// <summary>
/// Maps one environment variable name to one Key Vault secret name. The secret value is never stored.
/// </summary>
/// <param name="EnvironmentVariableName">The object key from the manifest, spelling unchanged.</param>
/// <param name="SecretName">The secret name string from the manifest, spelling unchanged.</param>
public sealed record EnvironmentMapping(string EnvironmentVariableName, string SecretName);
