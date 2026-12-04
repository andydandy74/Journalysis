using System;
using System.Collections.Generic;
using System.Linq;

namespace Journalysis.Core.Models;

/// <summary>
/// Represents a parsed Revit family type catalog: a TXT file that lists the types available for a family.
/// </summary>
/// <remarks>
/// The first line of a type catalog declares the delimiter followed by one or more parameter
/// declarations; every following line declares one type and its parameter values. The constructor
/// snapshots the supplied parameters and types, preserving file order. Only structured values are
/// retained; original lines and formatting are not kept. Each parameter's column-level flags are
/// derived from its values across all types at construction time.
/// </remarks>
/// <example>
/// <code>
/// ,Manufacturer##other##,Length##length##centimeters,Width##length##centimeters,Height##length##centimeters
/// MA36x30,Revit,36.5,2.75,30
/// MA40x24,Revit,40.5,3.25,24
/// </code>
/// </example>
public sealed class TypeCatalog
{
    /// <summary>
    /// Gets the encoding names accepted by <see cref="IsEncodingCorrect"/>: UTF-16 LE, UTF-8, and ANSI.
    /// </summary>
    public static IReadOnlyList<string> ExpectedEncodingNames { get; } =
        Array.AsReadOnly(["UTF-16 LE", "UTF-8", "ANSI"]);

    private IReadOnlyList<TypeCatalogType>? _identicalTypes;
    private IReadOnlyList<string>? _emptyParameterNames;
    private IReadOnlyList<string>? _identicalParameterNames;

    /// <summary>
    /// Initializes a parsed type catalog.
    /// </summary>
    /// <param name="delimiter">
    /// The character separating parameter declarations and values, taken from the first character of the first line.
    /// </param>
    /// <param name="parameters">Parameter declarations in file order.</param>
    /// <param name="types">Type definitions in file order.</param>
    /// <param name="encoding">
    /// Encoding detected from the source bytes: UTF-16 LE, UTF-16 BE, UTF-8, or ANSI.
    /// Inline text is reported as UTF-16 LE.
    /// </param>
    /// <param name="replacementCharacterCount">
    /// Number of U+FFFD replacement characters found in the parsed declaration and type lines.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> or <paramref name="types"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="parameters"/> or <paramref name="types"/> contains <see langword="null"/> entries.
    /// </exception>
    public TypeCatalog(char delimiter, IEnumerable<TypeCatalogParameter> parameters, IEnumerable<TypeCatalogType> types, string encoding, int replacementCharacterCount)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentException.ThrowIfNullOrWhiteSpace(encoding);
        ArgumentOutOfRangeException.ThrowIfNegative(replacementCharacterCount);

        var parameterSnapshot = parameters.ToArray();
        var typeSnapshot = types.ToArray();

        if (parameterSnapshot.Any(x => x is null))
        {
            throw new ArgumentException("Parameters cannot contain null entries.", nameof(parameters));
        }

        if (typeSnapshot.Any(x => x is null))
        {
            throw new ArgumentException("Types cannot contain null entries.", nameof(types));
        }

        for (var i = 0; i < parameterSnapshot.Length; i++)
        {
            var column = new string?[typeSnapshot.Length];
            for (var j = 0; j < typeSnapshot.Length; j++)
            {
                column[j] = i < typeSnapshot[j].Values.Count ? typeSnapshot[j].Values[i] : null;
            }

            parameterSnapshot[i].Initialize(column);
        }

        Delimiter = delimiter;
        Parameters = Array.AsReadOnly(parameterSnapshot);
        Types = Array.AsReadOnly(typeSnapshot);
        Encoding = encoding;
        ReplacementCharacterCount = replacementCharacterCount;
    }

    /// <summary>Gets the delimiter shared by the declaration line and the type lines.</summary>
    public char Delimiter { get; }

    /// <summary>
    /// Gets the encoding detected from the source bytes: UTF-16 LE, UTF-16 BE, UTF-8, or ANSI.
    /// A UTF-16 LE (FF FE), UTF-16 BE (FE FF) or UTF-8 (EF BB BF) BOM selects the encoding;
    /// without a BOM, strictly valid UTF-8 bytes are reported as UTF-8 and the rest as ANSI.
    /// Inline text is reported as UTF-16 LE.
    /// </summary>
    public string Encoding { get; }

    /// <summary>
    /// Gets the number of Unicode replacement characters (U+FFFD) found in the declaration line
    /// and every non-blank type line while parsing.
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
    /// Determines whether this catalog's encoding matches the expected encoding.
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

    /// <summary>Gets the parameter declarations in file order.</summary>
    public IReadOnlyList<TypeCatalogParameter> Parameters { get; }

    /// <summary>Gets the number of parameters declared in the catalog.</summary>
    public int ParameterCount => Parameters.Count;

    /// <summary>Gets the type definitions in file order.</summary>
    public IReadOnlyList<TypeCatalogType> Types { get; }

    /// <summary>Gets the number of types defined in the catalog.</summary>
    public int TypeCount => Types.Count;

    /// <summary>Gets the number of parameters that are empty in all types.</summary>
    public int EmptyParameterCount => Parameters.Count(parameter => parameter.IsEmptyInAllTypes);

    /// <summary>Gets the number of parameters that have identical values in all types.</summary>
    public int IdenticalParameterCount => Parameters.Count(parameter => parameter.HasIdenticalValuesInAllTypes);

    /// <summary>
    /// Gets the names of parameters that are empty in all types, in file order.
    /// The result is computed on first access and then cached.
    /// </summary>
    public IReadOnlyList<string> EmptyParameterNames => _emptyParameterNames ??= Array.AsReadOnly(
        Parameters.Where(parameter => parameter.IsEmptyInAllTypes).Select(parameter => parameter.Name).ToArray());

    /// <summary>
    /// Gets the names of parameters that have identical values in all types, in file order.
    /// The result is computed on first access and then cached.
    /// </summary>
    public IReadOnlyList<string> IdenticalParameterNames => _identicalParameterNames ??= Array.AsReadOnly(
        Parameters.Where(parameter => parameter.HasIdenticalValuesInAllTypes).Select(parameter => parameter.Name).ToArray());

    /// <summary>
    /// Gets the types that share all of their values with at least one other type in the catalog,
    /// in file order.
    /// </summary>
    /// <remarks>
    /// Every member of an identical group is included. Values are compared case-insensitively,
    /// with the shorter list padded by empty strings to the longer one; a missing trailing value
    /// therefore matches an empty trailing value. Type names are ignored and name lookups on this
    /// class remain case-sensitive. The result is computed on first access and then cached.
    /// An empty list is returned when there are fewer than two types or no two types share values.
    /// </remarks>
    public IReadOnlyList<TypeCatalogType> IdenticalTypes =>
        _identicalTypes ??= FindIdenticalTypes(Types);

    /// <summary>
    /// Gets the number of types that share all of their values with at least one other type.
    /// </summary>
    public int IdenticalTypeCount => IdenticalTypes.Count;

    /// <summary>
    /// Gets the first parameter declaration with the specified name, or <see langword="null"/> when none is found.
    /// Parameter names in a type catalog are case sensitive.
    /// </summary>
    /// <param name="name">Parameter name to search for.</param>
    public TypeCatalogParameter? GetParameterByName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Parameters.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.Ordinal));
    }

    /// <summary>
    /// Gets the first type with the specified name, or <see langword="null"/> when none is found.
    /// </summary>
    /// <param name="name">Type name to search for, compared case-sensitively.</param>
    public TypeCatalogType? GetTypeByName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Types.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.Ordinal));
    }

    /// <summary>
    /// Gets the value of a parameter for a named type, or <see langword="null"/> when the type or
    /// parameter is missing, or the type line has fewer values than the declaration has parameters.
    /// </summary>
    /// <param name="typeName">Name of the type to look up.</param>
    /// <param name="parameterName">Name of the parameter declaration to look up.</param>
    public string? GetValue(string typeName, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(parameterName);

        var type = GetTypeByName(typeName);
        if (type is null)
        {
            return null;
        }

        for (var i = 0; i < Parameters.Count; i++)
        {
            if (string.Equals(Parameters[i].Name, parameterName, StringComparison.Ordinal))
            {
                return i < type.Values.Count ? type.Values[i] : null;
            }
        }

        return null;
    }

    private static IReadOnlyList<TypeCatalogType> FindIdenticalTypes(IReadOnlyList<TypeCatalogType> types)
    {
        var counts = new Dictionary<TypeCatalogType, int>(TypeValuesComparer.Instance);
        foreach (var type in types)
        {
            counts[type] = counts.TryGetValue(type, out var count) ? count + 1 : 1;
        }

        return Array.AsReadOnly(types.Where(type => counts[type] > 1).ToArray());
    }

    /// <summary>
    /// Compares types by their values, ignoring case and treating missing trailing values as empty.
    /// </summary>
    private sealed class TypeValuesComparer : IEqualityComparer<TypeCatalogType>
    {
        internal static readonly TypeValuesComparer Instance = new();

        public bool Equals(TypeCatalogType? x, TypeCatalogType? y)
        {
            if (ReferenceEquals(x, y))
            {
                return true;
            }

            if (x is null || y is null)
            {
                return false;
            }

            var count = Math.Max(x.Values.Count, y.Values.Count);
            for (var i = 0; i < count; i++)
            {
                var left = i < x.Values.Count ? x.Values[i] : string.Empty;
                var right = i < y.Values.Count ? y.Values[i] : string.Empty;
                if (!string.Equals(left, right, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        public int GetHashCode(TypeCatalogType obj)
        {
            var hash = new HashCode();
            var last = obj.Values.Count - 1;
            while (last >= 0 && obj.Values[last].Length == 0)
            {
                last--;
            }

            for (var i = 0; i <= last; i++)
            {
                hash.Add(obj.Values[i], StringComparer.OrdinalIgnoreCase);
            }

            return hash.ToHashCode();
        }
    }

    /// <summary>Returns the name of the <see cref="TypeCatalog"/> type.</summary>
    public override string ToString() => nameof(TypeCatalog);
}
