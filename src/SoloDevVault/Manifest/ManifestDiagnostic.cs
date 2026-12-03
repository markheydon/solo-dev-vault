namespace SoloDevVault.Manifest;

/// <summary>
/// A fixed diagnostic produced when a manifest is rejected. Does not echo rejected vault, secret, or file body text.
/// </summary>
/// <param name="Rule">The broken validation rule.</param>
/// <param name="Location">Where the rule failed.</param>
/// <param name="Message">A fixed sentence for the rule.</param>
/// <param name="EnvironmentVariableNames">Legal environment variable names cited by the rule, in file order; otherwise empty.</param>
public sealed record ManifestDiagnostic(
    ManifestRule Rule,
    ManifestLocation Location,
    string Message,
    IReadOnlyList<string> EnvironmentVariableNames);
