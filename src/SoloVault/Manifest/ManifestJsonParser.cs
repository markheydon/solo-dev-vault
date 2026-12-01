using System.Text;
using System.Text.Json;

namespace SoloVault.Manifest;

/// <summary>
/// Parses UTF-8 JSON text into an accepted <see cref="RepositoryManifest"/> or a rejection diagnostic.
/// </summary>
internal static class ManifestJsonParser
{
    private const string VaultProperty = "vault";
    private const string EnvironmentProperty = "environment";

    internal static ManifestOutcome Parse(ReadOnlySpan<byte> utf8Json)
    {
        try
        {
            var reader = new Utf8JsonReader(utf8Json, new JsonReaderOptions
            {
                CommentHandling = JsonCommentHandling.Disallow,
                AllowTrailingCommas = false,
            });

            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.NotJsonObject));
            }

            var rootKeys = new HashSet<string>(StringComparer.Ordinal);
            var vaultPresent = false;
            var environmentPresent = false;
            string? vaultName = null;
            var vaultWasString = false;
            var environmentWasObject = false;
            List<EnvironmentMapping>? mappings = null;

            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    break;
                }

                if (reader.TokenType != JsonTokenType.PropertyName)
                {
                    return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.NotJsonObject));
                }

                var propertyName = reader.GetString()!;
                if (!rootKeys.Add(propertyName))
                {
                    return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.DuplicateKey));
                }

                if (propertyName is not VaultProperty and not EnvironmentProperty)
                {
                    return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.UnexpectedProperty));
                }

                if (!reader.Read())
                {
                    return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.NotJsonObject));
                }

                if (propertyName == VaultProperty)
                {
                    vaultPresent = true;
                    if (reader.TokenType == JsonTokenType.String)
                    {
                        vaultName = reader.GetString();
                        vaultWasString = true;
                    }
                    else
                    {
                        return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.VaultNotText));
                    }
                }
                else
                {
                    environmentPresent = true;
                    if (reader.TokenType != JsonTokenType.StartObject)
                    {
                        return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.EnvironmentNotObject));
                    }

                    environmentWasObject = true;
                    var environmentResult = ReadEnvironmentMappings(ref reader);
                    if (environmentResult.Outcome is not null)
                    {
                        return environmentResult.Outcome;
                    }

                    mappings = environmentResult.Mappings;
                }
            }

            if (reader.TokenType != JsonTokenType.EndObject)
            {
                return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.NotJsonObject));
            }

            if (!vaultPresent)
            {
                return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.VaultMissing));
            }

            if (!vaultWasString || vaultName is null)
            {
                return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.VaultNotText));
            }

            if (!ManifestNameValidator.IsValidVaultName(vaultName))
            {
                return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.VaultName));
            }

            if (!environmentPresent)
            {
                return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.EnvironmentMissing));
            }

            if (!environmentWasObject)
            {
                return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.EnvironmentNotObject));
            }

            if (mappings is null || mappings.Count == 0)
            {
                return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.EnvironmentEmpty));
            }

            var caseConflict = DetectCaseConflicts(mappings);
            if (caseConflict is not null)
            {
                return caseConflict;
            }

            return ManifestOutcome.Accepted(new RepositoryManifest(vaultName, mappings));
        }
        catch (JsonException)
        {
            return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.NotJsonObject));
        }
        catch (InvalidOperationException)
        {
            return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.NotJsonObject));
        }
    }

    private static EnvironmentReadResult ReadEnvironmentMappings(ref Utf8JsonReader reader)
    {
        var envKeys = new HashSet<string>(StringComparer.Ordinal);
        var mappings = new List<EnvironmentMapping>();

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                return new EnvironmentReadResult(mappings, null);
            }

            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                return new EnvironmentReadResult(null, ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.NotJsonObject)));
            }

            var environmentName = reader.GetString()!;
            if (!envKeys.Add(environmentName))
            {
                return new EnvironmentReadResult(null, ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.DuplicateKey)));
            }

            if (!ManifestNameValidator.IsValidEnvironmentName(environmentName))
            {
                return new EnvironmentReadResult(null, ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.EnvironmentName)));
            }

            if (!reader.Read())
            {
                return new EnvironmentReadResult(null, ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.NotJsonObject)));
            }

            if (reader.TokenType != JsonTokenType.String)
            {
                return new EnvironmentReadResult(
                    null,
                    ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForEnvironmentVariable(
                        ManifestRule.EnvironmentValueNotText,
                        environmentName)));
            }

            var secretName = reader.GetString()!;
            if (!ManifestNameValidator.IsValidSecretName(secretName))
            {
                return new EnvironmentReadResult(
                    null,
                    ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForEnvironmentVariable(
                        ManifestRule.SecretName,
                        environmentName)));
            }

            mappings.Add(new EnvironmentMapping(environmentName, secretName));
        }

        return new EnvironmentReadResult(null, ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.NotJsonObject)));
    }

    private static ManifestOutcome? DetectCaseConflicts(List<EnvironmentMapping> mappings)
    {
        for (var i = 0; i < mappings.Count; i++)
        {
            var left = mappings[i];
            var leftEnvFold = ManifestAscii.FoldEnglishAsciiCase(left.EnvironmentVariableName);
            for (var j = i + 1; j < mappings.Count; j++)
            {
                var right = mappings[j];
                var rightEnvFold = ManifestAscii.FoldEnglishAsciiCase(right.EnvironmentVariableName);
                if (leftEnvFold == rightEnvFold &&
                    !string.Equals(left.EnvironmentVariableName, right.EnvironmentVariableName, StringComparison.Ordinal))
                {
                    return ManifestOutcome.Rejected(
                        ManifestDiagnosticFactory.ForEnvironmentCaseConflict(
                            left.EnvironmentVariableName,
                            right.EnvironmentVariableName));
                }
            }
        }

        for (var i = 0; i < mappings.Count; i++)
        {
            var left = mappings[i];
            var leftSecretFold = ManifestAscii.FoldEnglishAsciiCase(left.SecretName);
            for (var j = i + 1; j < mappings.Count; j++)
            {
                var right = mappings[j];
                var rightSecretFold = ManifestAscii.FoldEnglishAsciiCase(right.SecretName);
                if (leftSecretFold == rightSecretFold &&
                    !string.Equals(left.SecretName, right.SecretName, StringComparison.Ordinal))
                {
                    return ManifestOutcome.Rejected(
                        ManifestDiagnosticFactory.ForSecretCaseConflict(
                            left.EnvironmentVariableName,
                            right.EnvironmentVariableName));
                }
            }
        }

        return null;
    }

    private sealed record EnvironmentReadResult(List<EnvironmentMapping>? Mappings, ManifestOutcome? Outcome);
}
