using System.Text;
using SoloDevVault.Manifest;

namespace SoloDevVault.Tests.Manifest;

internal static class ManifestTestHelpers
{
    internal static readonly RepositoryManifestReader Reader = new();

    internal static byte[] Utf8(string json) => Encoding.UTF8.GetBytes(json);

    internal static void AssertNoSentinel(ManifestDiagnostic diagnostic, params string[] sentinels)
    {
        foreach (var sentinel in sentinels)
        {
            Assert.DoesNotContain(sentinel, diagnostic.Message, StringComparison.Ordinal);
        }

        foreach (var name in diagnostic.EnvironmentVariableNames)
        {
            foreach (var sentinel in sentinels)
            {
                if (!IsLegalEnvironmentName(sentinel))
                {
                    Assert.NotEqual(sentinel, name);
                }
            }
        }
    }

    private static bool IsLegalEnvironmentName(string name)
    {
        if (name.Length is < 1 or > 128)
        {
            return false;
        }

        var first = name[0];
        if (!char.IsAsciiLetter(first) && first != '_')
        {
            return false;
        }

        foreach (var c in name)
        {
            if (!char.IsAsciiLetterOrDigit(c) && c != '_')
            {
                return false;
            }
        }

        return true;
    }
}
