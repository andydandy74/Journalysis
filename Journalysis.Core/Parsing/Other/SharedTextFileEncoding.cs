using System;
using System.Text;

namespace Journalysis.Core.Parsing;

/// <summary>
/// Detects the encoding of Revit text files that share the type-catalog and
/// shared-parameter layout: BOM first, then strict UTF-8 with an ANSI (Latin-1) fallback.
/// </summary>
internal static class SharedTextFileEncoding
{
    /// <summary>
    /// Returns the detected encoding name together with the matching <see cref="Encoding"/>.
    /// </summary>
    internal static (string Name, Encoding Encoding) Detect(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);

        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return ("UTF-16 LE", Encoding.Unicode);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return ("UTF-16 BE", Encoding.BigEndianUnicode);
        }

        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return ("UTF-8", new UTF8Encoding(false));
        }

        return IsStrictUtf8(bytes)
            ? ("UTF-8", new UTF8Encoding(false))
            : ("ANSI", Encoding.Latin1);
    }

    private static bool IsStrictUtf8(byte[] bytes)
    {
        try
        {
            _ = new UTF8Encoding(false, true).GetCharCount(bytes);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }
}
