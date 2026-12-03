namespace SoloDevVault.ChildProcess;

/// <summary>
/// The cause of a child run failure reported on <see cref="ChildRunOutcome"/> when the run did not exit normally.
/// </summary>
public enum ChildRunFailureKind
{
    /// <summary>The program name was null, empty, or whitespace only.</summary>
    Program,

    /// <summary>An environment name was null or failed the manifest environment-name rule.</summary>
    EnvironmentName,

    /// <summary>Two environment names matched under ordinal ignore-case comparison.</summary>
    Duplicate,

    /// <summary>The program did not start or the exit status could not be read after start.</summary>
    StartFailed,
}
