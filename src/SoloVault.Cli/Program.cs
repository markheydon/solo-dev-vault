using SoloVault.ChildProcess;
using SoloVault.Manifest;
using SoloVault.Run;
using SoloVault.Secrets;

var command = new RunCommand(
    new RepositoryManifestReader(),
    new RequiredSecretReader(),
    new ChildProcessHost());

return await command.ExecuteAsync(args, Console.Error, CancellationToken.None).ConfigureAwait(false);
