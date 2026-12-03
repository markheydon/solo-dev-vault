namespace SoloDevVault.ChildProcess;

/// <summary>
/// A completed child run that returned no exit status, with a fixed diagnostic message.
/// </summary>
/// <param name="Kind">The failure cause.</param>
/// <param name="Message">The fixed sentence for <paramref name="Kind"/>; no platform or supplied value text.</param>
/// <param name="ProgramName">The program name when <paramref name="Kind"/> is <see cref="ChildRunFailureKind.StartFailed"/>; otherwise null.</param>
/// <param name="FirstEnvironmentName">The earlier spelling when <paramref name="Kind"/> is <see cref="ChildRunFailureKind.Duplicate"/>; otherwise null.</param>
/// <param name="SecondEnvironmentName">The later spelling when <paramref name="Kind"/> is <see cref="ChildRunFailureKind.Duplicate"/>; otherwise null.</param>
public sealed record ChildRunFailure(
    ChildRunFailureKind Kind,
    string Message,
    string? ProgramName = null,
    string? FirstEnvironmentName = null,
    string? SecondEnvironmentName = null)
{
    /// <inheritdoc />
    public override string ToString() => "ChildRunFailure";
}
