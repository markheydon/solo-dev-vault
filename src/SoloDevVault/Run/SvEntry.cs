namespace SoloDevVault.Run;

/// <summary>
/// Dispatches executable-level <c>sv</c> invocations before <c>sv run</c>.
/// </summary>
public static class SvEntry
{
    /// <summary>
    /// Short hint when <c>sv</c> is invoked with no further words.
    /// </summary>
    public const string BareInvocationMessage = "Solo Dev Vault. Use sv run or sv --version.";

    /// <summary>
    /// Refusal text when the first word is not <c>run</c> and not exactly <c>--version</c>.
    /// </summary>
    public const string UnknownCommandMessage = "That command is not part of this install.";

    /// <summary>
    /// Routes <paramref name="arguments"/> to version output, bare and unknown diagnostics, or <paramref name="run"/>.
    /// </summary>
    /// <param name="arguments">Words after the executable; null is treated as no words.</param>
    /// <param name="output">Receives the version line only.</param>
    /// <param name="error">Receives bare and unknown diagnostic lines.</param>
    /// <param name="releaseIdentity">Informational version text without a <c>v</c> prefix.</param>
    /// <param name="run">Called only when the first word is exactly <c>run</c>.</param>
    /// <param name="cancellationToken">Passed through to <paramref name="run"/>.</param>
    /// <returns>0 for <c>--version</c>; 1 for bare or unknown invocations; otherwise the result from <paramref name="run"/>.</returns>
    public static async Task<int> ExecuteAsync(
        IReadOnlyList<string>? arguments,
        TextWriter output,
        TextWriter error,
        string releaseIdentity,
        Func<IReadOnlyList<string>?, TextWriter, CancellationToken, Task<int>> run,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(releaseIdentity);
        ArgumentNullException.ThrowIfNull(run);

        var words = arguments ?? [];

        if (words.Count == 0)
        {
            await error.WriteLineAsync(BareInvocationMessage).ConfigureAwait(false);
            return 1;
        }

        if (words.Count == 1 && string.Equals(words[0], "--version", StringComparison.Ordinal))
        {
            await output.WriteLineAsync($"sv {releaseIdentity}").ConfigureAwait(false);
            return 0;
        }

        if (string.Equals(words[0], "run", StringComparison.Ordinal))
        {
            return await run(words, error, cancellationToken).ConfigureAwait(false);
        }

        await error.WriteLineAsync(UnknownCommandMessage).ConfigureAwait(false);
        return 1;
    }
}
