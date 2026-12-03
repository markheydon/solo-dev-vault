using System.Diagnostics;

namespace SoloDevVault.ChildProcess;

/// <summary>
/// One environment name and value the caller asks the child process to see.
/// </summary>
/// <param name="Name">The environment variable name, which must pass validation before start.</param>
/// <param name="Value">The text delivered to the child; null is stored as empty text.</param>
[DebuggerDisplay("EnvironmentAssignment")]
public sealed record EnvironmentAssignment(string Name, string? Value)
{
    /// <inheritdoc />
    public override string ToString() => "EnvironmentAssignment";
}
