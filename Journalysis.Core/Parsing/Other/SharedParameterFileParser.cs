using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Journalysis.Core.Models;

namespace Journalysis.Core.Parsing;

/// <summary>
/// Parses Revit shared parameter files into a <see cref="SharedParameterFile"/>.
/// </summary>
/// <remarks>
/// A shared parameter file is tab-delimited. Leading <c>#</c> lines are kept as the file's
/// comments. Each <c>*</c> header declares a section and the names of its columns, for
/// example <c>*PARAM GUID NAME DATATYPE DATACATEGORY GROUP VISIBLE DESCRIPTION USERMODIFIABLE HIDEWHENNOVALUE</c>.
/// The lines below the header begin with the section keyword (for example <c>PARAM</c>) followed by
/// one value per named column; values may be quoted with
/// <c>"</c> when they contain a tab, and <c>""</c> represents a literal quote.
///
/// <para>
/// Columns are matched to model properties by header name (case-insensitively). Columns
/// absent from the header leave their property at its default (<see langword="null"/> for
/// text and category, <see langword="false"/> for flags). Unknown sections and comments
/// inside a section are ignored. Malformed lines are skipped and reported through
/// <see cref="SharedParameterFile.ParsingErrors"/> while later lines are still parsed.
/// Each group is linked to the parameters whose <see cref="SharedParameter.GroupId"/>
/// matches its <see cref="SharedParameterGroup.Id"/>.
/// </para>
///
/// <para>
/// File-based parsing uses the same BOM/UTF-8/ANSI detection as <see cref="TypeCatalogParser"/>.
/// Inline text supplied through a <see cref="TextReader"/> is assumed to be decoded already.
/// </para>
/// </remarks>
public sealed class SharedParameterFileParser
{
    private const string MetaSection = "*META";
    private const string GroupSection = "*GROUP";
    private const string ParamSection = "*PARAM";

    private const string VersionColumn = "VERSION";
    private const string MinVersionColumn = "MINVERSION";
    private const string IdColumn = "ID";
    private const string NameColumn = "NAME";
    private const string GuidColumn = "GUID";
    private const string DataTypeColumn = "DATATYPE";
    private const string DataCategoryColumn = "DATACATEGORY";
    private const string GroupColumn = "GROUP";
    private const string VisibleColumn = "VISIBLE";
    private const string DescriptionColumn = "DESCRIPTION";
    private const string UserModifiableColumn = "USERMODIFIABLE";
    private const string HideWhenNoValueColumn = "HIDEWHENNOVALUE";

    private enum Section
    {
        None,
        Meta,
        Group,
        Param,
    }

    /// <summary>Parses a shared parameter file from a file path.</summary>
    /// <param name="path">Path to a Revit shared parameter TXT file.</param>
    /// <returns>A parsed <see cref="SharedParameterFile"/> instance.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="path"/> is null, empty, or whitespace.
    /// </exception>
    public SharedParameterFile Parse(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var bytes = File.ReadAllBytes(path);
        var (encodingName, encoding) = SharedTextFileEncoding.Detect(bytes);
        using var reader = new StreamReader(
            new MemoryStream(bytes), encoding, detectEncodingFromByteOrderMarks: false);
        return Parse(reader, encodingName);
    }

    /// <summary>Parses shared parameter text from a reader at its current position.</summary>
    /// <param name="reader">Source reader positioned at the first line to parse.</param>
    /// <returns>A parsed <see cref="SharedParameterFile"/> instance.</returns>
    /// <remarks>The caller owns the reader. This method does not dispose or rewind it.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="reader"/> is <see langword="null"/>.</exception>
    public SharedParameterFile Parse(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return Parse(reader, "UTF-16 LE");
    }

    private SharedParameterFile Parse(TextReader reader, string encoding)
    {
        var comments = new List<string>();
        var replacementCharacterCount = 0;
        var groups = new List<(int Id, string Name)>();
        var parameters = new List<SharedParameter>();
        var parsingErrors = new List<SharedParameterFileParsingError>();
        int? version = null;
        int? minVersion = null;
        bool? preRevit2020 = null;
        var section = Section.None;
        var columns = Array.Empty<string>();
        var lineNumber = 0;

        while (reader.ReadLine() is { } rawLine)
        {
            lineNumber++;
            var line = rawLine.TrimStart('\uFEFF');
            replacementCharacterCount += CountReplacementCharacters(line);

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (line.StartsWith('#'))
            {
                if (section == Section.None && groups.Count == 0 && parameters.Count == 0
                    && version is null && minVersion is null)
                {
                    comments.Add(line);
                }

                continue;
            }

            if (line.StartsWith('*'))
            {
                var header = SplitFields(line);
                var name = header[0].Trim();
                columns = header.Select(x => x.Trim()).ToArray();

                switch (name.ToUpperInvariant())
                {
                    case MetaSection:
                        section = Section.Meta;
                        break;

                    case GroupSection:
                        section = CheckColumns(
                            name, columns, [IdColumn, NameColumn], lineNumber, rawLine, parsingErrors)
                            ? Section.Group
                            : Section.None;
                        break;

                    case ParamSection:
                        preRevit2020 = Array.FindIndex(
                            columns,
                            column => string.Equals(column, HideWhenNoValueColumn, StringComparison.OrdinalIgnoreCase)) < 0;
                        section = CheckColumns(
                            name, columns, [GuidColumn, NameColumn, DataTypeColumn, GroupColumn],
                            lineNumber, rawLine, parsingErrors)
                            ? Section.Param
                            : Section.None;
                        break;

                    default:
                        section = Section.None;
                        break;
                }

                continue;
            }

            try
            {
                switch (section)
                {
                    case Section.Meta:
                        var meta = ParseMetaLine(line, columns);
                        if (meta.Version is { } parsedVersion)
                        {
                            version = parsedVersion;
                        }

                        if (meta.MinVersion is { } parsedMinVersion)
                        {
                            minVersion = parsedMinVersion;
                        }

                        break;

                    case Section.Group:
                        groups.Add(ParseGroupLine(line, columns));
                        break;

                    case Section.Param:
                        parameters.Add(ParseParameterLine(line, columns));
                        break;
                }
            }
            catch (FormatException exception)
            {
                parsingErrors.Add(new SharedParameterFileParsingError(
                    lineNumber, rawLine, exception.Message));
            }
        }

        var linkedGroups = groups
            .Select(group => new SharedParameterGroup(
                group.Id, group.Name, parameters.Where(parameter => parameter.GroupId == group.Id)))
            .ToArray();

        return new SharedParameterFile(
            string.Join("\n", comments),
            version,
            minVersion,
            linkedGroups,
            parameters,
            encoding,
            replacementCharacterCount,
            parsingErrors,
            preRevit2020);
    }

    private static int CountReplacementCharacters(string line) =>
        line.Count(character => character == '\uFFFD');

    private static bool CheckColumns(
        string sectionName,
        string[] columns,
        string[] required,
        int lineNumber,
        string rawLine,
        List<SharedParameterFileParsingError> parsingErrors)
    {
        var missing = required
            .Where(name => Array.FindIndex(
                columns, column => string.Equals(column, name, StringComparison.OrdinalIgnoreCase)) < 0)
            .ToArray();

        if (missing.Length == 0)
        {
            return true;
        }

        parsingErrors.Add(new SharedParameterFileParsingError(
            lineNumber,
            rawLine,
            $"Section {sectionName} is missing required columns: {string.Join(", ", missing)}."));
        return false;
    }

    private static (int? Version, int? MinVersion) ParseMetaLine(string line, string[] columns)
    {
        var fields = SplitFields(line);
        return (
            ParseOptionalInteger(GetField(fields, columns, VersionColumn)),
            ParseOptionalInteger(GetField(fields, columns, MinVersionColumn)));
    }

    private static (int Id, string Name) ParseGroupLine(string line, string[] columns)
    {
        var fields = SplitFields(line);
        var idText = RequiredField(fields, columns, IdColumn);
        var name = RequiredField(fields, columns, NameColumn);

        if (!int.TryParse(idText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
        {
            throw new FormatException($"Group ID '{idText}' is not a valid integer.");
        }

        return (id, name.Trim());
    }

    private static SharedParameter ParseParameterLine(string line, string[] columns)
    {
        var fields = SplitFields(line);
        var guid = RequiredField(fields, columns, GuidColumn);
        var name = RequiredField(fields, columns, NameColumn);
        var dataType = RequiredField(fields, columns, DataTypeColumn);
        var groupIdText = RequiredField(fields, columns, GroupColumn);

        if (!int.TryParse(groupIdText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var groupId))
        {
            throw new FormatException($"Group ID '{groupIdText}' is not a valid integer.");
        }

        var description = GetField(fields, columns, DescriptionColumn);

        return new SharedParameter(
            guid,
            name,
            dataType,
            ParseOptionalInteger(GetField(fields, columns, DataCategoryColumn)),
            groupId,
            ParseFlag(GetField(fields, columns, VisibleColumn)),
            string.IsNullOrEmpty(description) ? null : description,
            ParseFlag(GetField(fields, columns, UserModifiableColumn)),
            ParseFlag(GetField(fields, columns, HideWhenNoValueColumn)));
    }

    private static string RequiredField(string[] fields, string[] columns, string column)
    {
        var value = GetField(fields, columns, column);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new FormatException($"Required field '{column}' is missing or empty.");
        }

        return value;
    }

    private static string? GetField(string[] fields, string[] columns, string column)
    {
        var index = Array.FindIndex(
            columns, candidate => string.Equals(candidate, column, StringComparison.OrdinalIgnoreCase));
        return index >= 0 && index < fields.Length ? fields[index] : null;
    }

    private static int? ParseOptionalInteger(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
        {
            throw new FormatException($"Invalid integer value '{value}'.");
        }

        return result;
    }

    private static bool ParseFlag(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return value switch
        {
            "1" => true,
            "0" => false,
            _ when value.Equals("true", StringComparison.OrdinalIgnoreCase) => true,
            _ when value.Equals("false", StringComparison.OrdinalIgnoreCase) => false,
            _ => throw new FormatException($"Invalid flag value '{value}'."),
        };
    }

    private static string[] SplitFields(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (character == '"')
            {
                if (inQuotes && index + 1 < line.Length && line[index + 1] == '"')
                {
                    current.Append('"');
                    index++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (character == '\t' && !inQuotes)
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(character);
            }
        }

        fields.Add(current.ToString());
        return fields.ToArray();
    }
}
