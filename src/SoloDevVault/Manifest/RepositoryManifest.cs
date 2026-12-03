namespace SoloDevVault.Manifest;

/// <summary>
/// An accepted repository manifest. Immutable; built only when every rule has passed.
/// </summary>
/// <param name="VaultName">The <c>vault</c> text, spelling unchanged.</param>
/// <param name="Mappings">One entry per <c>environment</c> property, in file order. At least one.</param>
public sealed record RepositoryManifest(string VaultName, IReadOnlyList<EnvironmentMapping> Mappings);
