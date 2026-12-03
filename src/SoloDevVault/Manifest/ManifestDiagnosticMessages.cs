namespace SoloDevVault.Manifest;

/// <summary>
/// Fixed UK English diagnostic sentences. Does not echo rejected manifest text.
/// </summary>
internal static class ManifestDiagnosticMessages
{
    internal const string Unreadable = "The manifest could not be read.";
    internal const string Empty = "The manifest is empty.";
    internal const string TooLarge = "The manifest is larger than 64 KB.";
    internal const string NotUtf8 = "The manifest is not UTF-8.";
    internal const string NotJsonObject = "The manifest is not a single JSON object.";
    internal const string DuplicateKey = "The manifest repeats a JSON key.";
    internal const string UnexpectedProperty = "The manifest has a property other than `vault` and `environment`.";
    internal const string VaultMustBeText = "`vault` must be a text vault name.";
    internal const string VaultName =
        "`vault` must be 3 to 24 ASCII letters, digits, and hyphens, start with a letter, end with a letter or digit, and contain no consecutive hyphens.";
    internal const string EnvironmentMustBeObject = "`environment` must be a JSON object.";
    internal const string EnvironmentEmpty = "`environment` must contain at least one mapping.";
    internal const string EnvironmentName =
        "An environment variable name must be 1 to 128 ASCII letters, digits, and underscores, and must start with a letter or underscore.";

    internal static string SecretMappingFor(string environmentVariableName) =>
        $"{environmentVariableName} must map to a secret name of 1 to 127 ASCII letters, digits, and hyphens.";

    internal static string EnvironmentCaseConflict(string first, string second) =>
        $"{first} and {second} differ only by letter case.";

    internal static string SecretCaseConflict(string first, string second) =>
        $"{first} and {second} map to secret names that differ only by letter case.";
}
