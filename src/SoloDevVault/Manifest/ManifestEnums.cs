namespace SoloDevVault.Manifest;

/// <summary>
/// The result kind returned by <see cref="RepositoryManifestReader"/>.
/// </summary>
public enum ManifestOutcomeKind
{
    /// <summary>No manifest file was found at the repository root.</summary>
    Absent,

    /// <summary>The manifest passed every validation rule.</summary>
    Accepted,

    /// <summary>The supplied manifest broke a validation rule.</summary>
    Rejected,
}

/// <summary>
/// The broken validation rule when a manifest is rejected.
/// </summary>
public enum ManifestRule
{
    /// <summary>The file exists but could not be read.</summary>
    Unreadable,

    /// <summary>The file has no bytes, or only a byte order mark.</summary>
    Empty,

    /// <summary>The file is larger than 64 KiB.</summary>
    TooLarge,

    /// <summary>The bytes are not valid UTF-8.</summary>
    NotUtf8,

    /// <summary>The text is not a single JSON object.</summary>
    NotJsonObject,

    /// <summary>A JSON object repeats a property name.</summary>
    DuplicateKey,

    /// <summary>The root object has a property other than <c>vault</c> and <c>environment</c>.</summary>
    UnexpectedProperty,

    /// <summary>The <c>vault</c> property is absent.</summary>
    VaultMissing,

    /// <summary>The <c>vault</c> property is not a JSON string.</summary>
    VaultNotText,

    /// <summary>The vault string fails the vault name rule.</summary>
    VaultName,

    /// <summary>The <c>environment</c> property is absent.</summary>
    EnvironmentMissing,

    /// <summary>The <c>environment</c> property is not a JSON object.</summary>
    EnvironmentNotObject,

    /// <summary>The <c>environment</c> object has no entries.</summary>
    EnvironmentEmpty,

    /// <summary>An environment object key fails the environment variable name rule.</summary>
    EnvironmentName,

    /// <summary>A mapping value is not a JSON string.</summary>
    EnvironmentValueNotText,

    /// <summary>A mapping value fails the secret name rule.</summary>
    SecretName,

    /// <summary>Two environment variable names differ only by ASCII letter case.</summary>
    EnvironmentCaseConflict,

    /// <summary>Two secret names differ only by ASCII letter case.</summary>
    SecretCaseConflict,
}

/// <summary>
/// Where a validation rule failed in the manifest document.
/// </summary>
public enum ManifestLocation
{
    /// <summary>The file as a whole.</summary>
    File,

    /// <summary>The <c>vault</c> property.</summary>
    Vault,

    /// <summary>The <c>environment</c> object or one of its keys.</summary>
    Environment,

    /// <summary>A legal environment variable whose value or secret name failed.</summary>
    EnvironmentVariable,
}
