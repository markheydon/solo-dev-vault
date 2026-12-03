using System.Text;
using System.Text.Json;

namespace SoloDevVault.Manifest;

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
            JsonTokenType vaultTokenType = default;
            string? vaultName = null;
            JsonTokenType environmentTokenType = default;
            List<RawEnvironmentEntry>? rawEnvironment = null;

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
                    vaultTokenType = reader.TokenType;
                    if (reader.TokenType == JsonTokenType.String)
                    {
                        vaultName = reader.GetString();
                    }
                }
                else
                {
                    environmentPresent = true;
                    environmentTokenType = reader.TokenType;
                    if (reader.TokenType == JsonTokenType.StartObject)
                    {
                        var environmentResult = ReadEnvironmentRaw(ref reader);
                        if (environmentResult.Outcome is not null)
                        {
                            return environmentResult.Outcome;
                        }

                        rawEnvironment = environmentResult.Entries;
                    }
                }
            }

            if (reader.TokenType != JsonTokenType.EndObject)
            {
                return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.NotJsonObject));
            }

            if (reader.Read())
            {
                return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.NotJsonObject));
            }

            if (!vaultPresent)
            {
                return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.VaultMissing));
            }

            if (vaultTokenType != JsonTokenType.String || vaultName is null)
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

            if (environmentTokenType != JsonTokenType.StartObject)
            {
                return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.EnvironmentNotObject));
            }

            if (rawEnvironment is null || rawEnvironment.Count == 0)
            {
                return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.EnvironmentEmpty));
            }

            var mappings = new List<EnvironmentMapping>();
            foreach (var entry in rawEnvironment)
            {
                if (!ManifestNameValidator.IsValidEnvironmentName(entry.Name))
                {
                    return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.EnvironmentName));
                }

                if (entry.ValueTokenType != JsonTokenType.String)
                {
                    return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForEnvironmentVariable(
                        ManifestRule.EnvironmentValueNotText,
                        entry.Name));
                }

                var secretName = entry.StringValue!;
                if (!ManifestNameValidator.IsValidSecretName(secretName))
                {
                    return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForEnvironmentVariable(
                        ManifestRule.SecretName,
                        entry.Name));
                }

                mappings.Add(new EnvironmentMapping(entry.Name, secretName));
            }

            var caseConflict = DetectCaseConflicts(mappings);
            if (caseConflict is not null)
            {
                return caseConflict;
            }

            return ManifestOutcome.Accepted(new RepositoryManifest(vaultName, mappings.ToArray()));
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

    private static EnvironmentReadResult ReadEnvironmentRaw(ref Utf8JsonReader reader)
    {
        var envKeys = new HashSet<string>(StringComparer.Ordinal);
        var entries = new List<RawEnvironmentEntry>();

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                return new EnvironmentReadResult(entries, null);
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

            if (!reader.Read())
            {
                return new EnvironmentReadResult(null, ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.NotJsonObject)));
            }

            var valueTokenType = reader.TokenType;
            string? stringValue = null;
            if (valueTokenType == JsonTokenType.String)
            {
                stringValue = reader.GetString();
            }
            else if (!reader.TrySkip())
            {
                return new EnvironmentReadResult(null, ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.NotJsonObject)));
            }

            entries.Add(new RawEnvironmentEntry(environmentName, valueTokenType, stringValue));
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

    private sealed record RawEnvironmentEntry(string Name, JsonTokenType ValueTokenType, string? StringValue);

    private sealed record EnvironmentReadResult(List<RawEnvironmentEntry>? Entries, ManifestOutcome? Outcome);
}
