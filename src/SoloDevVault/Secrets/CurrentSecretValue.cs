namespace SoloDevVault.Secrets;

/// <summary>
/// The current text of one named secret after a successful read.
/// </summary>
/// <param name="Name">The spelling the caller supplied for that position.</param>
/// <param name="Value">The vault text, unchanged, including empty or multiline content.</param>
public sealed record CurrentSecretValue(string Name, string Value)
{
    /// <inheritdoc />
    public override string ToString() => "CurrentSecretValue";
}
