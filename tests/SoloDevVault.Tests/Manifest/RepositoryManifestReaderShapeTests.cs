using SoloDevVault.Manifest;

namespace SoloDevVault.Tests.Manifest;

public sealed class RepositoryManifestReaderShapeTests
{
    [Fact]
    public void Parse_UnexpectedProperty_RejectedUnexpectedProperty()
    {
        const string json = """{"vault":"mark-dev-secrets","profiles":{},"environment":{"VAR_A":"secret-a"}}""";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));

        Assert.Equal(ManifestOutcomeKind.Rejected, outcome.Kind);
        Assert.Equal(ManifestRule.UnexpectedProperty, outcome.Diagnostic!.Rule);
        ManifestTestHelpers.AssertNoSentinel(outcome.Diagnostic, "profiles");
    }

    [Fact]
    public void Parse_EmptyEnvironment_RejectedEnvironmentEmpty()
    {
        const string json = """{"vault":"mark-dev-secrets","environment":{}}""";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));

        Assert.Equal(ManifestRule.EnvironmentEmpty, outcome.Diagnostic!.Rule);
    }

    [Fact]
    public void Parse_SharedSecretName_Accepted()
    {
        const string json = """
            {
              "vault": "mark-dev-secrets",
              "environment": {
                "VAR_ONE": "shared-secret",
                "VAR_TWO": "shared-secret"
              }
            }
            """;
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));

        Assert.Equal(ManifestOutcomeKind.Accepted, outcome.Kind);
        Assert.Equal(2, outcome.Manifest!.Mappings.Count);
        Assert.Equal("shared-secret", outcome.Manifest.Mappings[0].SecretName);
        Assert.Equal("shared-secret", outcome.Manifest.Mappings[1].SecretName);
    }

    [Fact]
    public void Parse_SecretWithConsecutiveHyphens_Accepted()
    {
        const string json = """{"vault":"mark-dev-secrets","environment":{"VAR_A":"freeagent--sandbox"}}""";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));

        Assert.Equal(ManifestOutcomeKind.Accepted, outcome.Kind);
        Assert.Equal("freeagent--sandbox", outcome.Manifest!.Mappings[0].SecretName);
    }

    [Fact]
    public void Parse_EnvironmentCaseConflict_RejectedWithoutSecretText()
    {
        const string json = """{"vault":"mark-dev-secrets","environment":{"FOO":"secret-a","foo":"secret-b"}}""";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));

        Assert.Equal(ManifestRule.EnvironmentCaseConflict, outcome.Diagnostic!.Rule);
        Assert.Equal(["FOO", "foo"], outcome.Diagnostic.EnvironmentVariableNames);
        ManifestTestHelpers.AssertNoSentinel(outcome.Diagnostic, "secret-a", "secret-b");
    }

    [Fact]
    public void Parse_SecretCaseConflict_RejectedWithoutSecretNames()
    {
        const string json = """{"vault":"mark-dev-secrets","environment":{"VAR_A":"Token","VAR_B":"token"}}""";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));

        Assert.Equal(ManifestRule.SecretCaseConflict, outcome.Diagnostic!.Rule);
        Assert.Equal(["VAR_A", "VAR_B"], outcome.Diagnostic.EnvironmentVariableNames);
        ManifestTestHelpers.AssertNoSentinel(outcome.Diagnostic, "Token", "token");
    }
}
