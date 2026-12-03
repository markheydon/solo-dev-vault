namespace SoloDevVault.Manifest;

/// <summary>
/// Validates vault, secret, and environment variable names per the manifest contract.
/// </summary>
internal static class ManifestNameValidator
{
    internal const int VaultNameMinLength = 3;
    internal const int VaultNameMaxLength = 24;
    internal const int SecretNameMaxLength = 127;
    internal const int EnvironmentNameMaxLength = 128;

    internal static bool IsValidVaultName(ReadOnlySpan<char> name)
    {
        if (name.Length < VaultNameMinLength || name.Length > VaultNameMaxLength)
        {
            return false;
        }

        if (!ManifestAscii.IsAsciiLetter(name[0]))
        {
            return false;
        }

        var last = name[^1];
        if (!ManifestAscii.IsAsciiLetterOrDigit(last))
        {
            return false;
        }

        var previousWasHyphen = false;
        foreach (var c in name)
        {
            if (!ManifestAscii.IsAsciiLetterOrDigitOrHyphen(c))
            {
                return false;
            }

            if (c == '-')
            {
                if (previousWasHyphen)
                {
                    return false;
                }

                previousWasHyphen = true;
            }
            else
            {
                previousWasHyphen = false;
            }
        }

        return true;
    }

    internal static bool IsValidSecretName(ReadOnlySpan<char> name)
    {
        if (name.Length is < 1 or > SecretNameMaxLength)
        {
            return false;
        }

        foreach (var c in name)
        {
            if (!ManifestAscii.IsAsciiLetterOrDigitOrHyphen(c))
            {
                return false;
            }
        }

        return true;
    }

    internal static bool IsValidEnvironmentName(ReadOnlySpan<char> name)
    {
        if (name.Length is < 1 or > EnvironmentNameMaxLength)
        {
            return false;
        }

        var first = name[0];
        if (!ManifestAscii.IsAsciiLetter(first) && first is not '_')
        {
            return false;
        }

        foreach (var c in name)
        {
            if (!ManifestAscii.IsAsciiLetterOrDigitOrUnderscore(c))
            {
                return false;
            }
        }

        return true;
    }
}
