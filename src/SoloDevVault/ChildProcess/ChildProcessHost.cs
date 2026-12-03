using System.Diagnostics;
using SoloDevVault.Manifest;

namespace SoloDevVault.ChildProcess;

/// <summary>
/// Starts one program with caller arguments and environment assignments, waits until it exits, and returns the outcome.
/// </summary>
public sealed class ChildProcessHost
{
    /// <summary>
    /// Starts <paramref name="program"/> with <paramref name="arguments"/> and <paramref name="environment"/>,
    /// waits until the child exits, and returns its exit status or a fixed failure.
    /// </summary>
    /// <param name="program">One program name; not interpreted as a shell command.</param>
    /// <param name="arguments">Ordered arguments; null is treated as empty.</param>
    /// <param name="environment">Ordered environment assignments; null is treated as empty.</param>
    /// <returns>The exit status or a failure that does not throw for rejected input or start errors.</returns>
    /// <remarks>
    /// There is no cancellation token; the host does not kill the child.
    /// If waiting for exit fails after a successful start, the outcome is <see cref="ChildRunFailureKind.StartFailed"/> and the child may still be running.
    /// </remarks>
#pragma warning disable CA1822 // Instance entry points are the public contract for later CLI wiring.
    public async Task<ChildRunOutcome> RunAsync(
        string program,
        IReadOnlyList<string>? arguments = null,
        IReadOnlyList<EnvironmentAssignment>? environment = null)
    {
        if (string.IsNullOrWhiteSpace(program))
        {
            return ChildRunOutcome.Failed(new ChildRunFailure(
                ChildRunFailureKind.Program,
                ChildRunMessages.ProgramMissing));
        }

        var assignments = environment ?? [];
        foreach (var assignment in assignments)
        {
            if (assignment is null
                || assignment.Name is null
                || !ManifestNameValidator.IsValidEnvironmentName(assignment.Name.AsSpan()))
            {
                return ChildRunOutcome.Failed(new ChildRunFailure(
                    ChildRunFailureKind.EnvironmentName,
                    ChildRunMessages.EnvironmentNameCheck));
            }
        }

        for (var i = 0; i < assignments.Count; i++)
        {
            var firstName = assignments[i].Name;
            for (var j = i + 1; j < assignments.Count; j++)
            {
                var secondName = assignments[j].Name;
                if (string.Equals(firstName, secondName, StringComparison.OrdinalIgnoreCase))
                {
                    return ChildRunOutcome.Failed(new ChildRunFailure(
                        ChildRunFailureKind.Duplicate,
                        ChildRunMessages.Duplicate(firstName, secondName),
                        FirstEnvironmentName: firstName,
                        SecondEnvironmentName: secondName));
                }
            }
        }

        var argumentList = arguments ?? [];
        foreach (var assignment in assignments)
        {
            var value = assignment.Value ?? string.Empty;
            if (value.Contains('\0', StringComparison.Ordinal))
            {
                return ChildRunOutcome.Failed(new ChildRunFailure(
                    ChildRunFailureKind.StartFailed,
                    ChildRunMessages.StartFailed(program),
                    ProgramName: program));
            }
        }

        foreach (var argument in argumentList)
        {
            if (argument is null)
            {
                return ChildRunOutcome.Failed(new ChildRunFailure(
                    ChildRunFailureKind.StartFailed,
                    ChildRunMessages.StartFailed(program),
                    ProgramName: program));
            }
        }

        var startInfo = BuildProcessStartInfo(program, argumentList, assignments);

        try
        {
            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return ChildRunOutcome.Failed(new ChildRunFailure(
                    ChildRunFailureKind.StartFailed,
                    ChildRunMessages.StartFailed(program),
                    ProgramName: program));
            }

            await process.WaitForExitAsync().ConfigureAwait(false);
            return ChildRunOutcome.Exited(process.ExitCode);
        }
        catch
        {
            return ChildRunOutcome.Failed(new ChildRunFailure(
                ChildRunFailureKind.StartFailed,
                ChildRunMessages.StartFailed(program),
                ProgramName: program));
        }
    }
#pragma warning restore CA1822

    internal static ProcessStartInfo BuildProcessStartInfo(
        string program,
        IReadOnlyList<string> arguments,
        IReadOnlyList<EnvironmentAssignment> environment)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = program,
            UseShellExecute = false,
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        if (environment.Count > 0)
        {
            _ = startInfo.Environment;
            foreach (var assignment in environment)
            {
                startInfo.Environment[assignment.Name] = assignment.Value ?? string.Empty;
            }
        }

        return startInfo;
    }
}
