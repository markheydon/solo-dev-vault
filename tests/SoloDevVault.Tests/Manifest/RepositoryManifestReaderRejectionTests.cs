using System.Text;
using SoloDevVault.Manifest;

namespace SoloDevVault.Tests.Manifest;

public sealed class RepositoryManifestReaderRejectionTests
{
    private const string VaultSentinel = "https://mark-dev-secrets.vault.azure.net/";
    private const string SecretSentinel = "Server=tcp:db;Password=plant-secret;";
    private const string EnvSentinel = "not a legal env";

    [Fact]
    public void Parse_EmptyFile_RejectedEmpty()
    {
        var outcome = ManifestTestHelpers.Reader.Parse(Array.Empty<byte>());
        AssertRejected(outcome, ManifestRule.Empty, ManifestLocation.File, []);
    }

    [Fact]
    public void Parse_BomOnly_RejectedEmpty()
    {
        var outcome = ManifestTestHelpers.Reader.Parse(new byte[] { 0xEF, 0xBB, 0xBF });
        AssertRejected(outcome, ManifestRule.Empty, ManifestLocation.File, []);
    }

    [Fact]
    public void Parse_NotUtf8_RejectedNotUtf8()
    {
        var outcome = ManifestTestHelpers.Reader.Parse(new byte[] { 0xFF, 0xFE, 0x7B, 0x7D });
        AssertRejected(outcome, ManifestRule.NotUtf8, ManifestLocation.File, []);
    }

    [Fact]
    public void Parse_NotJsonObject_RejectedNotJsonObject()
    {
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8("[]"));
        AssertRejected(outcome, ManifestRule.NotJsonObject, ManifestLocation.File, []);
    }

    [Fact]
    public void Parse_DuplicateRootKey_RejectedDuplicateKey()
    {
        const string json = "{\"vault\":\"mark-dev-secrets\",\"vault\":\"other\",\"environment\":{\"X\":\"y\"}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.DuplicateKey, ManifestLocation.File, []);
    }

    [Fact]
    public void Parse_DuplicateEnvironmentKey_RejectedDuplicateKey()
    {
        const string json = "{\"vault\":\"mark-dev-secrets\",\"environment\":{\"VAR_A\":\"secret-a\",\"VAR_A\":\"secret-b\"}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.DuplicateKey, ManifestLocation.File, []);
    }

    [Fact]
    public void Parse_MissingVault_RejectedVaultMissing()
    {
        const string json = "{\"environment\":{\"VAR_A\":\"secret-a\"}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.VaultMissing, ManifestLocation.Vault, []);
    }

    [Fact]
    public void Parse_TrailingComma_RejectedNotJsonObject()
    {
        const string json = "{\"vault\":\"mark-dev-secrets\",\"environment\":{\"VAR_A\":\"secret-a\",}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.NotJsonObject, ManifestLocation.File, []);
    }

    [Fact]
    public void Parse_JsonComment_RejectedNotJsonObject()
    {
        const string json = """
            {
              "vault": "mark-dev-secrets",
              // comment
              "environment": {
                "VAR_A": "secret-a"
              }
            }
            """;
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.NotJsonObject, ManifestLocation.File, []);
    }

    [Fact]
    public void Parse_VaultUrl_RejectedVaultNameWithoutSentinel()
    {
        var json = "{\"vault\":\"" + VaultSentinel + "\",\"environment\":{\"VAR_A\":\"secret-a\"}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.VaultName, ManifestLocation.Vault, [VaultSentinel]);
    }

    [Fact]
    public void Parse_ConnectionStringSecret_RejectedSecretName()
    {
        var json = "{\"vault\":\"mark-dev-secrets\",\"environment\":{\"LEGAL_VAR\":\"" + SecretSentinel + "\"}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.SecretName, ManifestLocation.EnvironmentVariable, [SecretSentinel]);
        Assert.Contains("LEGAL_VAR", outcome.Diagnostic!.EnvironmentVariableNames);
    }

    [Fact]
    public void Parse_IllegalEnvironmentKey_RejectedEnvironmentName()
    {
        var json = "{\"vault\":\"mark-dev-secrets\",\"environment\":{\"" + EnvSentinel + "\":\"secret-a\"}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.EnvironmentName, ManifestLocation.Environment, [EnvSentinel]);
    }

    [Fact]
    public void Parse_VaultTooShort_RejectedVaultName()
    {
        const string json = "{\"vault\":\"ab\",\"environment\":{\"VAR_A\":\"secret-a\"}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.VaultName, ManifestLocation.Vault, ["ab"]);
    }

    [Fact]
    public void Parse_VaultConsecutiveHyphens_RejectedVaultName()
    {
        const string json = "{\"vault\":\"mark--dev\",\"environment\":{\"VAR_A\":\"secret-a\"}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.VaultName, ManifestLocation.Vault, ["mark--dev"]);
    }

    [Fact]
    public void Parse_SecretWithUnderscore_RejectedSecretName()
    {
        const string json = "{\"vault\":\"mark-dev-secrets\",\"environment\":{\"VAR_A\":\"bad_secret_name\"}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.SecretName, ManifestLocation.EnvironmentVariable, ["bad_secret_name"]);
    }

    [Fact]
    public void Parse_WhitespaceInVaultName_RejectedVaultName()
    {
        const string json = "{\"vault\":\"mark dev\",\"environment\":{\"VAR_A\":\"secret-a\"}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.VaultName, ManifestLocation.Vault, ["mark dev"]);
    }

    [Fact]
    public void Parse_NonAsciiVaultName_RejectedVaultName()
    {
        const string json = "{\"vault\":\"märk-dev\",\"environment\":{\"VAR_A\":\"secret-a\"}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.VaultName, ManifestLocation.Vault, ["märk-dev"]);
    }

    [Fact]
    public void Parse_OverlongVaultName_RejectedVaultName()
    {
        var longVault = new string('a', 25);
        var json = "{\"vault\":\"" + longVault + "\",\"environment\":{\"VAR_A\":\"secret-a\"}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.VaultName, ManifestLocation.Vault, [longVault]);
    }

    [Fact]
    public void Parse_OverlongSecretName_RejectedSecretName()
    {
        var longSecret = new string('a', 128);
        var json = "{\"vault\":\"mark-dev-secrets\",\"environment\":{\"VAR_A\":\"" + longSecret + "\"}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.SecretName, ManifestLocation.EnvironmentVariable, [longSecret]);
    }

    [Fact]
    public void Parse_OverlongEnvironmentName_RejectedEnvironmentName()
    {
        var longEnv = new string('A', 129);
        var json = "{\"vault\":\"mark-dev-secrets\",\"environment\":{\"" + longEnv + "\":\"secret-a\"}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.EnvironmentName, ManifestLocation.Environment, [longEnv]);
    }

    [Fact]
    public void Parse_NonTextVaultValue_RejectedVaultNotText()
    {
        const string json = "{\"vault\":42,\"environment\":{\"VAR_A\":\"secret-a\"}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.VaultNotText, ManifestLocation.Vault, []);
    }

    [Fact]
    public void Parse_MissingEnvironment_RejectedEnvironmentMissing()
    {
        const string json = "{\"vault\":\"mark-dev-secrets\"}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.EnvironmentMissing, ManifestLocation.Environment, []);
    }

    [Fact]
    public void Parse_NonTextMappingValue_RejectedEnvironmentValueNotText()
    {
        const string json = "{\"vault\":\"mark-dev-secrets\",\"environment\":{\"VAR_A\":99}}";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.EnvironmentValueNotText, ManifestLocation.EnvironmentVariable, []);
        Assert.Equal("VAR_A", outcome.Diagnostic!.EnvironmentVariableNames[0]);
    }

    [Fact]
    public void Parse_TrailingJsonAfterRootObject_RejectedNotJsonObject()
    {
        const string json = """{"vault":"mark-dev-secrets","environment":{"VAR_A":"secret-a"}}{}""";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.NotJsonObject, ManifestLocation.File, []);
    }

    [Fact]
    public void Parse_TrailingArrayAfterRootObject_RejectedNotJsonObject()
    {
        const string json = """{"vault":"mark-dev-secrets","environment":{"VAR_A":"secret-a"}}[]""";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.NotJsonObject, ManifestLocation.File, []);
    }

    [Fact]
    public void Parse_TrailingNonJsonAfterRootObject_RejectedNotJsonObject()
    {
        const string json = """{"vault":"mark-dev-secrets","environment":{"VAR_A":"secret-a"}}not-json""";
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.NotJsonObject, ManifestLocation.File, []);
    }

    [Fact]
    public void Parse_EnvironmentFirstWithVaultAndSecretFaults_RejectedVaultNameFirst()
    {
        const string json = """
            {
              "environment": {
                "VAR_A": "bad_secret"
              },
              "vault": "https://mark-dev-secrets.vault.azure.net/"
            }
            """;
        var outcome = ManifestTestHelpers.Reader.Parse(ManifestTestHelpers.Utf8(json));
        AssertRejected(outcome, ManifestRule.VaultName, ManifestLocation.Vault, [VaultSentinel]);
    }

    private static void AssertRejected(
        ManifestOutcome outcome,
        ManifestRule rule,
        ManifestLocation location,
        string[] sentinels)
    {
        Assert.Equal(ManifestOutcomeKind.Rejected, outcome.Kind);
        Assert.NotNull(outcome.Diagnostic);
        Assert.Null(outcome.Manifest);
        Assert.Equal(rule, outcome.Diagnostic.Rule);
        Assert.Equal(location, outcome.Diagnostic.Location);
        ManifestTestHelpers.AssertNoSentinel(outcome.Diagnostic, sentinels);
    }
}
