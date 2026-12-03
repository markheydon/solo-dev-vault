using System.Text;
using System.Text.Json;

namespace SoloDevVault.Manifest;

/// <summary>
/// Reads and validates <c>solo-vault.json</c> at a repository root, or parses manifest bytes in memory.
/// </summary>
#pragma warning disable CA1822 // Instance entry points are the public contract for later CLI wiring.
public sealed class RepositoryManifestReader
{
    /// <summary>The sole manifest file name at a repository root.</summary>
    public const string FileName = "solo-vault.json";

    /// <summary>Maximum manifest size in bytes (64 KiB).</summary>
    public const int MaxFileBytes = 65536;

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private static readonly byte[] Utf8Bom = [0xEF, 0xBB, 0xBF];

    /// <summary>
    /// Parses manifest bytes the caller already holds. Never returns <see cref="ManifestOutcomeKind.Absent"/>.
    /// </summary>
    public ManifestOutcome Parse(ReadOnlySpan<byte> utf8Bytes)
    {
        if (utf8Bytes.Length == 0)
        {
            return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.Empty));
        }

        if (utf8Bytes.Length > MaxFileBytes)
        {
            return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.TooLarge));
        }

        var content = utf8Bytes;
        if (content.Length >= Utf8Bom.Length && content[..Utf8Bom.Length].SequenceEqual(Utf8Bom))
        {
            content = content[Utf8Bom.Length..];
        }

        if (content.Length == 0)
        {
            return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.Empty));
        }

        ReadOnlySpan<byte> jsonBytes;
        try
        {
            _ = StrictUtf8.GetCharCount(content);
            jsonBytes = content;
        }
        catch (DecoderFallbackException)
        {
            return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.NotUtf8));
        }

        try
        {
            return ManifestJsonParser.Parse(jsonBytes);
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

    /// <summary>
    /// Reads <c>solo-vault.json</c> under <paramref name="repositoryRoot"/> and validates it.
    /// </summary>
    /// <param name="repositoryRoot">Path to the repository root; only <see cref="FileName"/> is consulted.</param>
    /// <param name="cancellationToken">Passed through to the file read.</param>
    /// <exception cref="OperationCanceledException">Thrown when the read is cancelled.</exception>
    public async Task<ManifestOutcome> ReadAsync(string repositoryRoot, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(repositoryRoot);

        var manifestPath = Path.Combine(repositoryRoot, FileName);

        if (!Directory.Exists(repositoryRoot) || !File.Exists(manifestPath))
        {
            return ManifestOutcome.Absent;
        }

        FileInfo fileInfo;
        try
        {
            fileInfo = new FileInfo(manifestPath);
        }
        catch (IOException)
        {
            return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.Unreadable));
        }

        if (fileInfo.Length > MaxFileBytes)
        {
            return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.TooLarge));
        }

        byte[] bytes;
        try
        {
            await using var stream = new FileStream(
                manifestPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 4096,
                FileOptions.Asynchronous | FileOptions.SequentialScan);

            if (stream.Length > MaxFileBytes)
            {
                return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.TooLarge));
            }

            bytes = new byte[stream.Length];
            var offset = 0;
            while (offset < bytes.Length)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var read = await stream.ReadAsync(bytes.AsMemory(offset), cancellationToken).ConfigureAwait(false);
                if (read == 0)
                {
                    break;
                }

                offset += read;
            }

            if (offset < bytes.Length)
            {
                bytes = bytes[..offset];
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (UnauthorizedAccessException)
        {
            return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.Unreadable));
        }
        catch (IOException)
        {
            return ManifestOutcome.Rejected(ManifestDiagnosticFactory.ForRule(ManifestRule.Unreadable));
        }

        return Parse(bytes);
    }
}
#pragma warning restore CA1822
