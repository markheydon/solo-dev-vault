namespace SoloDevVault.Manifest;

/// <summary>
/// Builds <see cref="ManifestDiagnostic"/> values with fixed messages and allowed environment variable names.
/// </summary>
internal static class ManifestDiagnosticFactory
{
    internal static ManifestDiagnostic ForRule(ManifestRule rule) => rule switch
    {
        ManifestRule.Unreadable => File(ManifestRule.Unreadable, ManifestDiagnosticMessages.Unreadable),
        ManifestRule.Empty => File(ManifestRule.Empty, ManifestDiagnosticMessages.Empty),
        ManifestRule.TooLarge => File(ManifestRule.TooLarge, ManifestDiagnosticMessages.TooLarge),
        ManifestRule.NotUtf8 => File(ManifestRule.NotUtf8, ManifestDiagnosticMessages.NotUtf8),
        ManifestRule.NotJsonObject => File(ManifestRule.NotJsonObject, ManifestDiagnosticMessages.NotJsonObject),
        ManifestRule.DuplicateKey => File(ManifestRule.DuplicateKey, ManifestDiagnosticMessages.DuplicateKey),
        ManifestRule.UnexpectedProperty => File(ManifestRule.UnexpectedProperty, ManifestDiagnosticMessages.UnexpectedProperty),
        ManifestRule.VaultMissing => Vault(ManifestRule.VaultMissing, ManifestDiagnosticMessages.VaultMustBeText),
        ManifestRule.VaultNotText => Vault(ManifestRule.VaultNotText, ManifestDiagnosticMessages.VaultMustBeText),
        ManifestRule.VaultName => Vault(ManifestRule.VaultName, ManifestDiagnosticMessages.VaultName),
        ManifestRule.EnvironmentMissing => Environment(ManifestRule.EnvironmentMissing, ManifestDiagnosticMessages.EnvironmentMustBeObject),
        ManifestRule.EnvironmentNotObject => Environment(ManifestRule.EnvironmentNotObject, ManifestDiagnosticMessages.EnvironmentMustBeObject),
        ManifestRule.EnvironmentEmpty => Environment(ManifestRule.EnvironmentEmpty, ManifestDiagnosticMessages.EnvironmentEmpty),
        ManifestRule.EnvironmentName => Environment(ManifestRule.EnvironmentName, ManifestDiagnosticMessages.EnvironmentName),
        _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, null),
    };

    internal static ManifestDiagnostic ForEnvironmentVariable(
        ManifestRule rule,
        string environmentVariableName)
    {
        var message = ManifestDiagnosticMessages.SecretMappingFor(environmentVariableName);
        return new ManifestDiagnostic(
            rule,
            ManifestLocation.EnvironmentVariable,
            message,
            [environmentVariableName]);
    }

    internal static ManifestDiagnostic ForEnvironmentCaseConflict(string first, string second) =>
        new(
            ManifestRule.EnvironmentCaseConflict,
            ManifestLocation.EnvironmentVariable,
            ManifestDiagnosticMessages.EnvironmentCaseConflict(first, second),
            [first, second]);

    internal static ManifestDiagnostic ForSecretCaseConflict(string first, string second) =>
        new(
            ManifestRule.SecretCaseConflict,
            ManifestLocation.EnvironmentVariable,
            ManifestDiagnosticMessages.SecretCaseConflict(first, second),
            [first, second]);

    private static ManifestDiagnostic File(ManifestRule rule, string message) =>
        new(rule, ManifestLocation.File, message, []);

    private static ManifestDiagnostic Vault(ManifestRule rule, string message) =>
        new(rule, ManifestLocation.Vault, message, []);

    private static ManifestDiagnostic Environment(ManifestRule rule, string message) =>
        new(rule, ManifestLocation.Environment, message, []);
}
