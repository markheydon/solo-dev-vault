using System.Reflection;
using SoloVault.ChildProcess;
using SoloVault.Manifest;
using SoloVault.Run;
using SoloVault.Secrets;

var releaseIdentity = Assembly
    .GetExecutingAssembly()
    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
    ?.InformationalVersion
    ?? "0.0.0";

var runCommand = new RunCommand(
    new RepositoryManifestReader(),
    new RequiredSecretReader(),
    new ChildProcessHost());

return await SvEntry.ExecuteAsync(
    args,
    Console.Out,
    Console.Error,
    releaseIdentity,
    (arguments, error, cancellationToken) =>
        runCommand.ExecuteAsync(arguments, error, cancellationToken),
    CancellationToken.None).ConfigureAwait(false);
