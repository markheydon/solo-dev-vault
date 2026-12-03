namespace SoloDevVault.Manifest;

/// <summary>
/// The result of reading or parsing a repository manifest. Validation does not throw for rule failures.
/// </summary>
public sealed record ManifestOutcome
{
    /// <summary>
    /// Creates an outcome when no manifest file exists at the repository root.
    /// </summary>
    public static ManifestOutcome Absent { get; } = new(ManifestOutcomeKind.Absent, null, null);

    private ManifestOutcome(ManifestOutcomeKind kind, RepositoryManifest? manifest, ManifestDiagnostic? diagnostic)
    {
        Kind = kind;
        Manifest = manifest;
        Diagnostic = diagnostic;
    }

    /// <summary>Whether the file was absent, accepted, or rejected.</summary>
    public ManifestOutcomeKind Kind { get; }

    /// <summary>The accepted manifest when <see cref="Kind"/> is <see cref="ManifestOutcomeKind.Accepted"/>; otherwise null.</summary>
    public RepositoryManifest? Manifest { get; }

    /// <summary>The diagnostic when <see cref="Kind"/> is <see cref="ManifestOutcomeKind.Rejected"/>; otherwise null.</summary>
    public ManifestDiagnostic? Diagnostic { get; }

    /// <summary>Creates an outcome when every rule passed.</summary>
    public static ManifestOutcome Accepted(RepositoryManifest manifest) =>
        new(ManifestOutcomeKind.Accepted, manifest, null);

    /// <summary>Creates an outcome when a rule failed.</summary>
    public static ManifestOutcome Rejected(ManifestDiagnostic diagnostic) =>
        new(ManifestOutcomeKind.Rejected, null, diagnostic);
}
