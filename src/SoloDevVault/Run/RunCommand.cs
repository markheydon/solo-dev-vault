using SoloDevVault.ChildProcess;
using SoloDevVault.Manifest;
using SoloDevVault.Secrets;

namespace SoloDevVault.Run;

/// <summary>
/// Composes manifest reading, required-secret reads, and child process start for <c>sv run</c>.
/// </summary>
public sealed class RunCommand
{
    private readonly RepositoryManifestReader _manifests;
    private readonly RequiredSecretReader _secrets;
    private readonly ChildProcessHost _children;

    /// <summary>
    /// Creates a composer that uses the supplied manifest reader, secret reader, and child host.
    /// </summary>
    /// <param name="manifests">Reads <c>solo-vault.json</c> for the current directory.</param>
    /// <param name="secrets">Reads current secret values for an accepted manifest.</param>
    /// <param name="children">Starts the program with mapped environment assignments.</param>
    public RunCommand(
        RepositoryManifestReader manifests,
        RequiredSecretReader secrets,
        ChildProcessHost children)
    {
        ArgumentNullException.ThrowIfNull(manifests);
        ArgumentNullException.ThrowIfNull(secrets);
        ArgumentNullException.ThrowIfNull(children);
        _manifests = manifests;
        _secrets = secrets;
        _children = children;
    }

    /// <summary>
    /// Validates invocation, reads the manifest and secrets for the current directory, starts the program, and returns its exit code or <c>1</c> when the program does not start.
    /// </summary>
    /// <param name="arguments">Words after the executable; null is treated as no words.</param>
    /// <param name="error">Receives one diagnostic line when the program does not start; success writes nothing.</param>
    /// <param name="cancellationToken">Passed to manifest and secret reads; cancellation is not caught.</param>
    /// <returns>The child exit status when the program starts; otherwise <c>1</c>.</returns>
    public async Task<int> ExecuteAsync(
        IReadOnlyList<string>? arguments,
        TextWriter error,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(error);

        var words = arguments ?? [];

        if (words.Count == 0 || !string.Equals(words[0], "run", StringComparison.Ordinal))
        {
            await error.WriteLineAsync(RunMessages.UnknownCommand).ConfigureAwait(false);
            return 1;
        }

        if (words.Count < 2 || string.IsNullOrWhiteSpace(words[1]))
        {
            await error.WriteLineAsync(RunMessages.ProgramMissing).ConfigureAwait(false);
            return 1;
        }

        var program = words[1];
        if (program.Length > 0 && program[0] == '-')
        {
            await error.WriteLineAsync(RunMessages.OptionsNotAccepted).ConfigureAwait(false);
            return 1;
        }

        var childArguments = words.Count > 2 ? words.Skip(2).ToArray() : Array.Empty<string>();

        var repositoryRoot = Directory.GetCurrentDirectory();
        var manifestOutcome = await _manifests.ReadAsync(repositoryRoot, cancellationToken).ConfigureAwait(false);

        if (manifestOutcome.Kind == ManifestOutcomeKind.Absent)
        {
            await error.WriteLineAsync(RunMessages.NoManifestInCurrentDirectory).ConfigureAwait(false);
            return 1;
        }

        if (manifestOutcome.Kind == ManifestOutcomeKind.Rejected)
        {
            await error.WriteLineAsync(manifestOutcome.Diagnostic!.Message).ConfigureAwait(false);
            return 1;
        }

        var manifest = manifestOutcome.Manifest!;
        var secretNames = manifest.Mappings.Select(static mapping => mapping.SecretName).ToArray();

        var secretOutcome = await _secrets
            .ReadAsync(manifest.VaultName, secretNames, cancellationToken)
            .ConfigureAwait(false);

        if (secretOutcome.Kind == SecretReadOutcomeKind.Failed)
        {
            await error.WriteLineAsync(secretOutcome.Failure!.Message).ConfigureAwait(false);
            return 1;
        }

        var values = secretOutcome.Values!;
        var environment = new EnvironmentAssignment[manifest.Mappings.Count];
        for (var i = 0; i < manifest.Mappings.Count; i++)
        {
            environment[i] = new EnvironmentAssignment(
                manifest.Mappings[i].EnvironmentVariableName,
                values[i].Value);
        }

        var childOutcome = await _children
            .RunAsync(program, childArguments, environment)
            .ConfigureAwait(false);

        if (childOutcome.Kind == ChildRunOutcomeKind.Exited)
        {
            return childOutcome.ExitCode!.Value;
        }

        await error.WriteLineAsync(childOutcome.Failure!.Message).ConfigureAwait(false);
        return 1;
    }
}
