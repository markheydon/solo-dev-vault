namespace SoloDevVault.ChildProcess;

/// <summary>
/// Whether a child run exited with a status or failed before or during the run.
/// </summary>
public sealed record ChildRunOutcome
{
    private ChildRunOutcome(ChildRunOutcomeKind kind, int? exitCode, ChildRunFailure? failure)
    {
        Kind = kind;
        ExitCode = exitCode;
        Failure = failure;
    }

    /// <summary>Whether the child exited or the run failed.</summary>
    public ChildRunOutcomeKind Kind { get; }

    /// <summary>The exit status when <see cref="Kind"/> is <see cref="ChildRunOutcomeKind.Exited"/>; otherwise null.</summary>
    public int? ExitCode { get; }

    /// <summary>The failure when <see cref="Kind"/> is <see cref="ChildRunOutcomeKind.Failed"/>; otherwise null.</summary>
    public ChildRunFailure? Failure { get; }

    /// <summary>Creates an outcome when the child process exited.</summary>
    public static ChildRunOutcome Exited(int exitCode) =>
        new(ChildRunOutcomeKind.Exited, exitCode, null);

    /// <summary>Creates an outcome when the run could not complete with an exit status.</summary>
    public static ChildRunOutcome Failed(ChildRunFailure failure) =>
        new(ChildRunOutcomeKind.Failed, null, failure);

    /// <inheritdoc />
    public override string ToString() => "ChildRunOutcome";
}

/// <summary>Whether <see cref="ChildRunOutcome"/> carries an exit status or a failure.</summary>
public enum ChildRunOutcomeKind
{
    /// <summary>The child process exited and <see cref="ChildRunOutcome.ExitCode"/> is set.</summary>
    Exited,

    /// <summary>The run failed and <see cref="ChildRunOutcome.Failure"/> is set.</summary>
    Failed,
}
