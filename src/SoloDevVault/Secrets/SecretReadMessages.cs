namespace SoloDevVault.Secrets;

internal static class SecretReadMessages
{
    internal const string VaultNameCheck = "The vault name check failed.";
    internal const string NoSecretNamesCheck = "The no secret names check failed.";
    internal const string SecretNameCheck = "The secret name check failed.";

    internal static string NotSignedInBeforeRead(string vault) =>
        $"Not signed in for vault '{vault}'.";

    internal static string NotSignedInDuringRead(string vault, string secret) =>
        $"Not signed in for vault '{vault}' while reading '{secret}'.";

    internal static string NotAllowed(string vault, string secret) =>
        $"Not allowed to read '{secret}' in vault '{vault}'.";

    internal static string NoCurrentValue(string vault, string secret) =>
        $"No current value for '{secret}' in vault '{vault}'.";

    internal static string VaultUnreachableDuringRead(string vault, string secret) =>
        $"Vault '{vault}' could not be reached while reading '{secret}'.";

    internal static string UnreadableDuringRead(string vault, string secret) =>
        $"Secret '{secret}' in vault '{vault}' could not be read.";

    internal static string UnreadableBeforeRead(string vault) =>
        $"A secret in vault '{vault}' could not be read.";

    internal static string MessageFor(
        SecretReadFailureKind kind,
        string? vaultName,
        string? secretName,
        bool duringNamedRead)
    {
        return kind switch
        {
            SecretReadFailureKind.VaultName => VaultNameCheck,
            SecretReadFailureKind.NoSecretNames => NoSecretNamesCheck,
            SecretReadFailureKind.SecretName => SecretNameCheck,
            SecretReadFailureKind.NotSignedIn => duringNamedRead
                ? NotSignedInDuringRead(vaultName!, secretName!)
                : NotSignedInBeforeRead(vaultName!),
            SecretReadFailureKind.NotAllowed => NotAllowed(vaultName!, secretName!),
            SecretReadFailureKind.NoCurrentValue => NoCurrentValue(vaultName!, secretName!),
            SecretReadFailureKind.VaultUnreachable => VaultUnreachableDuringRead(vaultName!, secretName!),
            SecretReadFailureKind.Unreadable => duringNamedRead
                ? UnreadableDuringRead(vaultName!, secretName!)
                : UnreadableBeforeRead(vaultName!),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }
}
