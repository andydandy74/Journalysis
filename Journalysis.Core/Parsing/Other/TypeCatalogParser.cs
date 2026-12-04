using System;
using System.Collections.Generic;
using System.IO;
using Journalysis.Core.Models;

namespace Journalysis.Core.Parsing;

/// <summary>
/// Parses Revit family type catalog TXT files into a <see cref="TypeCatalog"/>.
/// </summary>
/// <remarks>
/// The first non-blank line declares the delimiter (its first character) followed by
/// parameter declarations in the form <c>Parameter Name##Parameter Type##Units</c>,
/// separated by that delimiter. Every following non-blank line declares one type:
/// a non-empty type name followed by delimiter-separated values, one per declared
/// parameter. Values beyond the declared parameter count are ignored; trailing values
/// that are absent are left out, and the model treats them as empty.
///
/// <para>
/// File-based parsing determines the encoding from the file bytes. A UTF-16 LE (FF FE),
/// UTF-16 BE (FE FF) or UTF-8 (EF BB BF) BOM selects that encoding; without a BOM, bytes
/// that are strictly valid UTF-8 are read as UTF-8 and all others as ANSI (Latin-1).
/// The detected name is stored on the resulting <see cref="TypeCatalog"/>. Inline text is
/// already decoded and is reported as UTF-16 LE.
/// </para>
///
/// <para>
/// Parameter declarations are strict: each must have a non-empty name and at least
/// two <c>##</c> separators (units may be empty). Type lines must have a non-empty
/// type name. An empty file, a file with only blank lines, or a malformed line throws
/// <see cref="InvalidDataException"/>. A <c>#</c> delimiter conflicts with the
/// <c>##</c> separator and is not supported.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// ,Manufacturer##other##,Length##length##centimeters
/// MA36x30,Revit,36.5
/// MA40x24,Revit,40.5
/// </code>
/// </example>
public sealed class TypeCatalogParser
{
    private const string ParameterSeparator = "##";
    private const int ParameterPartCount = 3;

    /// <summary>Parses a type catalog from a file path.</summary>
    /// <param name="path">Path to a type catalog TXT file.</param>
    /// <returns>A parsed <see cref="TypeCatalog"/> instance.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is null, empty, or whitespace.</exception>
    /// <exception cref="InvalidDataException">
    /// The file has no declaration line, a declaration is malformed, or a type line has no name.
    /// </exception>
    public TypeCatalog Parse(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var bytes = File.ReadAllBytes(path);
        var (encodingName, encoding) = SharedTextFileEncoding.Detect(bytes);
        using var reader = new StreamReader(new MemoryStream(bytes), encoding, detectEncodingFromByteOrderMarks: false);
        return Parse(reader, encodingName);
    }

    /// <summary>Parses a type catalog from a file path using an explicitly selected encoding.</summary>
    /// <param name="path">Path to a type catalog TXT file.</param>
    /// <param name="encoding">
    /// One of the names in <see cref="TypeCatalog.ExpectedEncodingNames"/>, compared case-insensitively.
    /// This is the intended fix for replacement characters caused by automatic encoding detection.
    /// </param>
    /// <returns>A parsed <see cref="TypeCatalog"/> instance reporting the supplied encoding.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is null, empty, or whitespace.</exception>
    /// <exception cref="ArgumentException"><paramref name="encoding"/> is not a supported encoding name.</exception>
    /// <exception cref="InvalidDataException">
    /// The file has no declaration line, a declaration is malformed, or a type line has no name.
    /// </exception>
    public TypeCatalog Parse(string path, string encoding)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var (name, selectedEncoding) = TypeCatalog.ResolveEncoding(encoding);
        var bytes = File.ReadAllBytes(path);
        using var reader = new StreamReader(
            new MemoryStream(bytes), selectedEncoding, detectEncodingFromByteOrderMarks: false);
        return Parse(reader, name);
    }

    /// <summary>Parses type catalog text from a <see cref="TextReader"/> starting at its current position.</summary>
    /// <param name="reader">Source reader positioned at the first line to parse.</param>
    /// <returns>A parsed <see cref="TypeCatalog"/> instance.</returns>
    /// <remarks>The caller owns the reader. This method does not dispose or rewind it.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="reader"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidDataException">
    /// There is no declaration line, a declaration is malformed, or a type line has no name.
    /// </exception>
    public TypeCatalog Parse(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return Parse(reader, "UTF-16 LE");
    }

    private TypeCatalog Parse(TextReader reader, string encoding)
    {
        var lineNumber = 0;
        var replacementCharacterCount = 0;
        string? declarationLine = null;
        var declarationLineNumber = 0;

        while (reader.ReadLine() is { } line)
        {
            lineNumber++;
            replacementCharacterCount += CountReplacementCharacters(line);
            var text = line.TrimStart('\uFEFF');
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            declarationLine = text;
            declarationLineNumber = lineNumber;
            break;
        }

        if (declarationLine is null)
        {
            throw new InvalidDataException("The type catalog has no parameter declaration line.");
        }

        var delimiter = declarationLine[0];
        var parameters = new List<TypeCatalogParameter>();
        foreach (var declaration in declarationLine[1..].Split(delimiter))
        {
            parameters.Add(ParseParameterDeclaration(declaration, declarationLineNumber));
        }

        var types = new List<TypeCatalogType>();
        while (reader.ReadLine() is { } line)
        {
            lineNumber++;
            replacementCharacterCount += CountReplacementCharacters(line);
            var text = line.TrimStart('\uFEFF');
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            types.Add(ParseTypeLine(text, delimiter, parameters.Count, lineNumber));
        }

        return new TypeCatalog(delimiter, parameters, types, encoding, replacementCharacterCount);
    }

    private static int CountReplacementCharacters(string line) =>
        line.Count(character => character == '\uFFFD');

    private static TypeCatalogParameter ParseParameterDeclaration(string declaration, int lineNumber)
    {
        var parts = declaration.Split(ParameterSeparator, ParameterPartCount, StringSplitOptions.None);
        if (parts.Length < ParameterPartCount || string.IsNullOrWhiteSpace(parts[0]))
        {
            throw new InvalidDataException(
                $"Invalid parameter declaration on line {lineNumber}: '{declaration}'.");
        }

        return new TypeCatalogParameter(parts[0], parts[1], parts[2]);
    }

    private static TypeCatalogType ParseTypeLine(string line, char delimiter, int parameterCount, int lineNumber)
    {
        var fields = line.Split(delimiter);
        if (string.IsNullOrWhiteSpace(fields[0]))
        {
            throw new InvalidDataException($"Type definition on line {lineNumber} has no type name.");
        }

        var values = fields[1..Math.Min(fields.Length, parameterCount + 1)];
        return new TypeCatalogType(fields[0], values);
    }
}
