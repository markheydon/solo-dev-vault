namespace SoloDevVault.Manifest;

/// <summary>
/// ASCII-only helpers for manifest name comparison.
/// </summary>
internal static class ManifestAscii
{
    internal static bool IsAsciiLetterOrDigitOrHyphen(char c) =>
        IsAsciiLetter(c) || IsAsciiDigit(c) || c == '-';

    internal static bool IsAsciiLetterOrDigitOrUnderscore(char c) =>
        IsAsciiLetter(c) || IsAsciiDigit(c) || c == '_';

    internal static bool IsAsciiLetter(char c) =>
        (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');

    internal static bool IsAsciiLetterOrDigit(char c) =>
        IsAsciiLetter(c) || IsAsciiDigit(c);

    private static bool IsAsciiDigit(char c) => c >= '0' && c <= '9';

    /// <summary>
    /// Maps ASCII <c>A-Z</c> to <c>a-z</c> only; other code units are unchanged.
    /// </summary>
    internal static string FoldEnglishAsciiCase(ReadOnlySpan<char> value)
    {
        if (value.IsEmpty)
        {
            return string.Empty;
        }

        Span<char> buffer = value.Length <= 256 ? stackalloc char[value.Length] : new char[value.Length];
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            buffer[i] = c >= 'A' && c <= 'Z' ? (char)(c + ('a' - 'A')) : c;
        }

        return new string(buffer);
    }
}
