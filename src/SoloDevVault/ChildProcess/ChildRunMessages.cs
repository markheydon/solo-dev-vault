namespace SoloDevVault.ChildProcess;

internal static class ChildRunMessages
{
    internal const string ProgramMissing = "The program is missing.";
    internal const string EnvironmentNameCheck = "The environment name check failed.";

    internal static string Duplicate(string first, string second) =>
        "The environment names '" + first + "' and '" + second + "' are duplicates.";

    internal static string StartFailed(string program) =>
        "The program '" + program + "' could not be started.";
}
