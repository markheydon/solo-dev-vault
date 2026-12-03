using SoloDevVault.Manifest;

namespace SoloDevVault.Tests.Manifest;

public sealed class RepositoryManifestReaderReadTests
{
    [Fact]
    public async Task ReadAsync_NoManifestFile_Absent()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        var root = Path.Combine(Path.GetTempPath(), "solo-vault-absent-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var outcome = await ManifestTestHelpers.Reader.ReadAsync(root, cancellationToken);

            Assert.Equal(ManifestOutcomeKind.Absent, outcome.Kind);
            Assert.Null(outcome.Manifest);
            Assert.Null(outcome.Diagnostic);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ReadAsync_MissingRepositoryRoot_Absent()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        var root = Path.Combine(Path.GetTempPath(), "solo-vault-missing-root-" + Guid.NewGuid().ToString("N"));
        var outcome = await ManifestTestHelpers.Reader.ReadAsync(root, cancellationToken);

        Assert.Equal(ManifestOutcomeKind.Absent, outcome.Kind);
        Assert.Null(outcome.Manifest);
        Assert.Null(outcome.Diagnostic);
    }

    [Fact]
    public async Task ReadAsync_FileLargerThanLimit_RejectedTooLarge()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        var root = Path.Combine(Path.GetTempPath(), "solo-vault-large-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var path = Path.Combine(root, RepositoryManifestReader.FileName);
            await using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var padding = new byte[RepositoryManifestReader.MaxFileBytes];
                stream.Write(padding);
                stream.WriteByte((byte)'x');
            }

            var outcome = await ManifestTestHelpers.Reader.ReadAsync(root, cancellationToken);

            Assert.Equal(ManifestOutcomeKind.Rejected, outcome.Kind);
            Assert.Equal(ManifestRule.TooLarge, outcome.Diagnostic!.Rule);
            Assert.Equal(ManifestLocation.File, outcome.Diagnostic.Location);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ReadAsync_CanonicalOnDisk_Accepted()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        var root = Path.Combine(Path.GetTempPath(), "solo-vault-read-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            const string json = """
                {
                  "vault": "mark-dev-secrets",
                  "environment": {
                    "FREEAGENT_CLIENT_ID": "freeagent-sandbox-client-id",
                    "FREEAGENT_CLIENT_SECRET": "freeagent-sandbox-client-secret"
                  }
                }
                """;
            await File.WriteAllTextAsync(Path.Combine(root, RepositoryManifestReader.FileName), json, cancellationToken);

            var outcome = await ManifestTestHelpers.Reader.ReadAsync(root, cancellationToken);

            Assert.Equal(ManifestOutcomeKind.Accepted, outcome.Kind);
            Assert.Equal("mark-dev-secrets", outcome.Manifest!.VaultName);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
