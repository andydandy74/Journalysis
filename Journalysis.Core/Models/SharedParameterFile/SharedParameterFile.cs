using System;
using System.Collections.Generic;
using System.Linq;

namespace Journalysis.Core.Models;

/// <summary>
/// Represents a parsed Revit shared parameter file.
/// </summary>
/// <remarks>
/// The constructor snapshots the supplied groups and parameters, preserving file order.
/// Comment lines from anywhere in the file are kept as a single string joined with <c>\n</c>,
/// with the leading <c>#</c> and surrounding whitespace removed from each line.
/// </remarks>
public sealed class SharedParameterFile
{
    /// <summary>
    /// Gets the encoding names accepted by <see cref="IsEncodingCorrect"/>: UTF-16 LE, UTF-8, and ANSI.
    /// </summary>
    public static IReadOnlyList<string> ExpectedEncodingNames { get; } =
        Array.AsReadOnly(["UTF-16 LE", "UTF-8", "ANSI"]);

    /// <summary>
    /// Initializes a parsed shared parameter file.
    /// </summary>
    /// <param name="comments">
    /// Comment lines joined with <c>\n</c> with the leading <c>#</c> and surrounding
    /// whitespace removed from each line, or <see cref="string.Empty"/> when the file has none.
    /// </param>
    /// <param name="version">Current file format version, when available.</param>
    /// <param name="minVersion">Minimum supported file format version, when available.</param>
    /// <param name="groups">Groups in file order.</param>
    /// <param name="parameters">Parameters in file order.</param>
    /// <param name="encoding">
    /// Encoding detected from the source bytes: UTF-16 LE, UTF-16 BE, UTF-8, or ANSI.
    /// Inline text is reported as UTF-16 LE.
    /// </param>
    /// <param name="replacementCharacterCount">
    /// Number of U+FFFD replacement characters found in the parsed lines.
    /// </param>
    /// <param name="parsingErrors">
    /// Recoverable parsing errors, or <see langword="null"/> when no errors were reported.
    /// </param>
    /// <param name="preRevit2020">
    /// Whether the file was created before Revit 2020, inferred by the parser from the absence
    /// of the <c>HIDEWHENNOVALUE</c> column in the last <c>*PARAM</c> header;
    /// <see langword="null"/> when the file has no <c>*PARAM</c> header.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="comments"/>, <paramref name="groups"/>, or <paramref name="parameters"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="groups"/>, <paramref name="parameters"/>, or <paramref name="parsingErrors"/>
    /// contains <see langword="null"/> entries.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="replacementCharacterCount"/> is negative.
    /// </exception>
    internal SharedParameterFile(
        string comments,
        int? version,
        int? minVersion,
        IEnumerable<SharedParameterGroup> groups,
        IEnumerable<SharedParameter> parameters,
        string encoding,
        int replacementCharacterCount,
        IReadOnlyList<SharedParameterFileParsingError>? parsingErrors = null,
        bool? preRevit2020 = null)
    {
        ArgumentNullException.ThrowIfNull(comments);
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentException.ThrowIfNullOrWhiteSpace(encoding);
        ArgumentOutOfRangeException.ThrowIfNegative(replacementCharacterCount);

        var groupSnapshot = groups.ToArray();
        var parameterSnapshot = parameters.ToArray();

        if (groupSnapshot.Any(x => x is null))
        {
            throw new ArgumentException("Groups cannot contain null entries.", nameof(groups));
        }

        if (parameterSnapshot.Any(x => x is null))
        {
            throw new ArgumentException("Parameters cannot contain null entries.", nameof(parameters));
        }

        var parsingErrorSnapshot = parsingErrors?.ToArray() ?? Array.Empty<SharedParameterFileParsingError>();
        if (parsingErrorSnapshot.Any(x => x is null))
        {
            throw new ArgumentException("Parsing errors cannot contain null entries.", nameof(parsingErrors));
        }

        Comments = comments;
        Encoding = encoding;
        ReplacementCharacterCount = replacementCharacterCount;
        Version = version;
        MinVersion = minVersion;
        Groups = Array.AsReadOnly(groupSnapshot);
        Parameters = Array.AsReadOnly(parameterSnapshot);
        UngroupedParameters = Array.AsReadOnly(
            parameterSnapshot.Where(parameter => parameter.Group is null).ToArray());
        ParsingErrors = Array.AsReadOnly(parsingErrorSnapshot);
        PreRevit2020 = preRevit2020;
    }

    /// <summary>
    /// Gets the comment lines collected from anywhere in the file, joined with <c>\n</c> with the
    /// leading <c>#</c> and surrounding whitespace removed from each line.
    /// </summary>
    /// <remarks>An empty string is returned when the file has no comment lines.</remarks>
    public string Comments { get; }

    /// <summary>
    /// Gets the encoding detected from the source bytes: UTF-16 LE, UTF-16 BE, UTF-8, or ANSI.
    /// A UTF-16 LE (FF FE), UTF-16 BE (FE FF) or UTF-8 (EF BB BF) BOM selects the encoding;
    /// without a BOM, strictly valid UTF-8 bytes are reported as UTF-8 and the rest as ANSI.
    /// Inline text is reported as UTF-16 LE.
    /// </summary>
    public string Encoding { get; }

    /// <summary>
    /// Gets the number of Unicode replacement characters (U+FFFD) found while parsing.
    /// </summary>
    /// <remarks>
    /// A non-zero count usually means the source bytes were not decoded cleanly, for example a
    /// file reported as UTF-8 that contains invalid sequences. The count is supplied by the parser;
    /// inline text is counted the same way.
    /// </remarks>
    public int ReplacementCharacterCount { get; }

    /// <summary>
    /// Gets whether any replacement character was found in the parsed lines.
    /// </summary>
    /// <remarks>Equivalent to <see cref="ReplacementCharacterCount"/> &gt; 0.</remarks>
    public bool HasReplacementCharacters => ReplacementCharacterCount > 0;

    /// <summary>
    /// Determines whether this file's encoding matches the expected encoding.
    /// </summary>
    /// <param name="expectedEncoding">
    /// One of the names in <see cref="ExpectedEncodingNames"/>, compared case-insensitively.
    /// </param>
    /// <returns><see langword="true"/> when <see cref="Encoding"/> matches; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="expectedEncoding"/> is not a supported name.</exception>
    public bool IsEncodingCorrect(string expectedEncoding)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedEncoding);

        if (!ExpectedEncodingNames.Contains(expectedEncoding, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                $"Unknown expected encoding '{expectedEncoding}'. Valid values: {string.Join(", ", ExpectedEncodingNames)}.",
                nameof(expectedEncoding));
        }

        return string.Equals(Encoding, expectedEncoding, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Gets the groups in file order.</summary>
    public IReadOnlyList<SharedParameterGroup> Groups { get; }

    /// <summary>Gets the number of groups in the file.</summary>
    public int GroupCount => Groups.Count;

    /// <summary>Gets the minimum supported file format version, when available.</summary>
    public int? MinVersion { get; }

    /// <summary>Gets the parameters in file order.</summary>
    public IReadOnlyList<SharedParameter> Parameters { get; }

    /// <summary>Gets the number of parameters in the file.</summary>
    public int ParameterCount => Parameters.Count;

    /// <summary>
    /// Gets the parameters whose <see cref="SharedParameter.Group"/> is <see langword="null"/>,
    /// in file order.
    /// </summary>
    /// <remarks>
    /// These parameters reference a numeric group ID with no matching <c>*GROUP</c> entry.
    /// They are still included in <see cref="Parameters"/>.
    /// </remarks>
    public IReadOnlyList<SharedParameter> UngroupedParameters { get; }

    /// <summary>Gets the number of parameters with no resolved group.</summary>
    public int UngroupedParameterCount => UngroupedParameters.Count;

    /// <summary>Gets whether any parameters have no resolved group.</summary>
    /// <remarks>Equivalent to <see cref="UngroupedParameterCount"/> &gt; 0.</remarks>
    public bool HasUngroupedParameters => UngroupedParameterCount > 0;

    /// <summary>
    /// Gets whether the file was created before Revit 2020, inferred from the absence of the
    /// <c>HIDEWHENNOVALUE</c> column in the last <c>*PARAM</c> header.
    /// </summary>
    /// <remarks>
    /// <see langword="true"/> when the column is missing, <see langword="false"/> when it is present,
    /// and <see langword="null"/> when the file declares no <c>*PARAM</c> header.
    /// </remarks>
    public bool? PreRevit2020 { get; }

    /// <summary>Gets whether any recoverable parsing errors were reported.</summary>
    public bool HasParsingErrors => ParsingErrors.Count > 0;

    /// <summary>Gets the number of recoverable parsing errors.</summary>
    public int ParsingErrorCount => ParsingErrors.Count;

    /// <summary>Gets recoverable parsing errors in encounter order.</summary>
    public IReadOnlyList<SharedParameterFileParsingError> ParsingErrors { get; }

    /// <summary>Gets the current file format version, when available.</summary>
    public int? Version { get; }

    /// <summary>
    /// Gets the first group with the specified name, or <see langword="null"/> when none is found.
    /// </summary>
    /// <param name="name">Display name to search for (case-insensitive).</param>
    public SharedParameterGroup? GetGroupByName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Groups.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Gets the first parameter with the specified name, or <see langword="null"/> when none is found.
    /// </summary>
    /// <param name="name">Display name to search for (case-insensitive).</param>
    public SharedParameter? GetParameterByName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Parameters.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Gets parameters matching all of the supplied predicates.
    /// </summary>
    /// <param name="predicates">Conditions combined with AND. When empty, all parameters are returned.</param>
    /// <returns>The matching parameters in file order.</returns>
    /// <example>
    /// <c>GetParameters(p => p.DataType == "TEXT", p => p.HideWhenNoValue)</c>
    /// </example>
    /// <exception cref="ArgumentNullException"><paramref name="predicates"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="predicates"/> contains <see langword="null"/> entries.</exception>
    public IReadOnlyList<SharedParameter> GetParameters(params Func<SharedParameter, bool>[] predicates)
    {
        ArgumentNullException.ThrowIfNull(predicates);

        if (predicates.Any(x => x is null))
        {
            throw new ArgumentException("Predicates cannot contain null entries.", nameof(predicates));
        }

        return predicates.Length == 0
            ? Parameters
            : Parameters.Where(p => predicates.All(predicate => predicate(p))).ToArray();
    }

    /// <summary>Returns the name of the <see cref="SharedParameterFile"/> type.</summary>
    public override string ToString() => nameof(SharedParameterFile);
}
