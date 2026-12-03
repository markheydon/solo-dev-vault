namespace SoloDevVault.Secrets;

/// <summary>
/// Whether a required-secret read succeeded with current values or failed with no values.
/// </summary>
public sealed record SecretReadOutcome
{
    private SecretReadOutcome(
        SecretReadOutcomeKind kind,
        IReadOnlyList<CurrentSecretValue>? values,
        SecretReadFailure? failure)
    {
        Kind = kind;
        Values = values;
        Failure = failure;
    }

    /// <summary>Whether the read succeeded or failed.</summary>
    public SecretReadOutcomeKind Kind { get; }

    /// <summary>One entry per requested name in order when <see cref="Kind"/> is <see cref="SecretReadOutcomeKind.Succeeded"/>; otherwise null.</summary>
    public IReadOnlyList<CurrentSecretValue>? Values { get; }

    /// <summary>The failure when <see cref="Kind"/> is <see cref="SecretReadOutcomeKind.Failed"/>; otherwise null.</summary>
    public SecretReadFailure? Failure { get; }

    /// <summary>Creates an outcome when every named secret was read.</summary>
    public static SecretReadOutcome Succeeded(IReadOnlyList<CurrentSecretValue> values) =>
        new(SecretReadOutcomeKind.Succeeded, values, null);

    /// <summary>Creates an outcome when the read could not complete.</summary>
    public static SecretReadOutcome Failed(SecretReadFailure failure) =>
        new(SecretReadOutcomeKind.Failed, null, failure);
}

/// <summary>Whether <see cref="SecretReadOutcome"/> carries values or a failure.</summary>
public enum SecretReadOutcomeKind
{
    /// <summary>Every requested name has a current value.</summary>
    Succeeded,

    /// <summary>No values were returned.</summary>
    Failed,
}
