using System.Text;
using SoloDevVault.Manifest;

namespace SoloDevVault.Tests.Manifest;

public sealed class RepositoryManifestReaderTests
{
    private const string CanonicalJson = """
        {
          "vault": "mark-dev-secrets",
          "environment": {
            "FREEAGENT_CLIENT_ID": "freeagent-sandbox-client-id",
            "FREEAGENT_CLIENT_SECRET": "freeagent-sandbox-client-secret"
          }
        }
        """;

    [Fact]
    public void Parse_CanonicalExample_Accepted()
    {
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(CanonicalJson));

        Assert.Equal(ManifestOutcomeKind.Accepted, outcome.Kind);
        Assert.NotNull(outcome.Manifest);
        Assert.Null(outcome.Diagnostic);
        Assert.Equal("mark-dev-secrets", outcome.Manifest.VaultName);
        Assert.Equal(2, outcome.Manifest.Mappings.Count);
        Assert.Equal("FREEAGENT_CLIENT_ID", outcome.Manifest.Mappings[0].EnvironmentVariableName);
        Assert.Equal("freeagent-sandbox-client-id", outcome.Manifest.Mappings[0].SecretName);
        Assert.Equal("FREEAGENT_CLIENT_SECRET", outcome.Manifest.Mappings[1].EnvironmentVariableName);
        Assert.Equal("freeagent-sandbox-client-secret", outcome.Manifest.Mappings[1].SecretName);
        Assert.IsType<EnvironmentMapping[]>(outcome.Manifest.Mappings);
    }

    [Fact]
    public void Parse_EnvironmentKeysInFileOrder_PreservesOrder()
    {
        const string json = """
            {
              "vault": "mark-dev-secrets",
              "environment": {
                "B_VAR": "secret-b",
                "A_VAR": "secret-a"
              }
            }
            """;

        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));

        Assert.Equal(ManifestOutcomeKind.Accepted, outcome.Kind);
        Assert.NotNull(outcome.Manifest);
        Assert.Equal("B_VAR", outcome.Manifest.Mappings[0].EnvironmentVariableName);
        Assert.Equal("A_VAR", outcome.Manifest.Mappings[1].EnvironmentVariableName);
    }

    [Fact]
    public void Parse_EmptyBytes_RejectedEmpty()
    {
        var outcome = ManifestTestHelpers.Reader.Parse(ReadOnlySpan<byte>.Empty);

        Assert.Equal(ManifestOutcomeKind.Rejected, outcome.Kind);
        Assert.Equal(ManifestRule.Empty, outcome.Diagnostic!.Rule);
    }

    [Fact]
    public void Parse_TooLarge_RejectedTooLarge()
    {
        var bytes = new byte[RepositoryManifestReader.MaxFileBytes + 1];
        bytes[0] = (byte)' ';
        var outcome = ManifestTestHelpers.Reader.Parse(bytes);

        Assert.Equal(ManifestOutcomeKind.Rejected, outcome.Kind);
        Assert.Equal(ManifestRule.TooLarge, outcome.Diagnostic!.Rule);
    }
}
