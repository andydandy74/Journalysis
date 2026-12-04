using System;
using System.Collections.Generic;
using System.Linq;
using Journalysis.Core.Models;

namespace Journalysis.Core.Analysis;

/// <summary>
/// Compares the parameter declarations of multiple type catalogs by parameter name.
/// </summary>
/// <remarks>
/// Parameter names are matched case-sensitively; data types and units are compared
/// case-insensitively. Duplicate names within one catalog use the first declaration.
/// The catalog declaring the most parameters shared by every catalog defines the row order;
/// names found only in later catalogs are appended at the end. Flags that compare values
/// require at least two catalogs declaring the parameter and are otherwise false.
/// At least two type catalogs are required for a comparison.
/// </remarks>
public static class TypeCatalogParameterComparisonAnalyzer
{
    /// <summary>Compares the parameters of the supplied type catalogs.</summary>
    /// <param name="catalogs">Type catalogs in input order.</param>
    /// <returns>A comparison containing one row per parameter name and summary counts.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="catalogs"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="catalogs"/> contains fewer than two catalogs or <see langword="null"/> entries.
    /// </exception>
    public static TypeCatalogParameterComparison Analyze(IReadOnlyList<TypeCatalog> catalogs)
    {
        ArgumentNullException.ThrowIfNull(catalogs);

        if (catalogs.Count < 2)
        {
            throw new ArgumentException("At least two type catalogs are required for a comparison.", nameof(catalogs));
        }

        if (catalogs.Any(catalog => catalog is null))
        {
            throw new ArgumentException("Catalogs cannot contain null entries.", nameof(catalogs));
        }

        var referenceIndex = FindReferenceCatalogIndex(catalogs);
        var names = GetOrderedParameterNames(catalogs, referenceIndex);
        var rows = names.Select(name => BuildRow(name, catalogs)).ToArray();

        return new TypeCatalogParameterComparison(
            ReferenceCatalogIndex: referenceIndex,
            Rows: Array.AsReadOnly(rows),
            SharedParameterCount: rows.Count(row => row.IsPresentInAllCatalogs),
            PartiallyPresentParameterCount: rows.Count(row => !row.IsPresentInAllCatalogs),
            PositionDifferenceCount: rows.Count(row => row.PresentCatalogCount > 1 && !row.HasIdenticalPosition),
            DataTypeDifferenceCount: rows.Count(row => row.PresentCatalogCount > 1 && !row.HasIdenticalDataType),
            UnitDifferenceCount: rows.Count(row => row.PresentCatalogCount > 1 && !row.HasIdenticalUnit));
    }

    private static int FindReferenceCatalogIndex(IReadOnlyList<TypeCatalog> catalogs)
    {
        var shared = new HashSet<string>(
            catalogs[0].Parameters.Select(parameter => parameter.Name),
            StringComparer.Ordinal);

        foreach (var catalog in catalogs.Skip(1))
        {
            shared.IntersectWith(catalog.Parameters.Select(parameter => parameter.Name));
        }

        var bestIndex = 0;
        var bestCount = -1;
        for (var i = 0; i < catalogs.Count; i++)
        {
            var count = catalogs[i].Parameters.Count(parameter => shared.Contains(parameter.Name));
            if (count > bestCount)
            {
                bestIndex = i;
                bestCount = count;
            }
        }

        return bestIndex;
    }

    private static IReadOnlyList<string> GetOrderedParameterNames(
        IReadOnlyList<TypeCatalog> catalogs,
        int referenceIndex)
    {
        var names = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        AppendNames(catalogs[referenceIndex], names, seen);
        for (var i = 0; i < catalogs.Count; i++)
        {
            if (i != referenceIndex)
            {
                AppendNames(catalogs[i], names, seen);
            }
        }

        return names;
    }

    private static void AppendNames(TypeCatalog catalog, List<string> names, HashSet<string> seen)
    {
        foreach (var parameter in catalog.Parameters)
        {
            if (seen.Add(parameter.Name))
            {
                names.Add(parameter.Name);
            }
        }
    }

    private static TypeCatalogParameterRow BuildRow(string name, IReadOnlyList<TypeCatalog> catalogs)
    {
        var occurrences = new TypeCatalogParameterOccurrence[catalogs.Count];

        for (var i = 0; i < catalogs.Count; i++)
        {
            var position = FindPosition(catalogs[i], name);
            occurrences[i] = position is { } index
                ? new TypeCatalogParameterOccurrence(
                    i,
                    true,
                    index,
                    catalogs[i].Parameters[index].ParameterType,
                    catalogs[i].Parameters[index].Units)
                : new TypeCatalogParameterOccurrence(i, false, null, null, null);
        }

        var present = occurrences.Where(occurrence => occurrence.IsPresent).ToArray();
        var comparable = present.Length > 1;

        return new TypeCatalogParameterRow(
            name,
            comparable && present.Select(x => x.Position!.Value).Distinct().Count() == 1,
            comparable && present.Select(x => x.DataType!).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 1,
            comparable && present.Select(x => x.Units!).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 1,
            present.Length == catalogs.Count,
            present.Length,
            Array.AsReadOnly(occurrences));
    }

    private static int? FindPosition(TypeCatalog catalog, string name)
    {
        for (var i = 0; i < catalog.Parameters.Count; i++)
        {
            if (string.Equals(catalog.Parameters[i].Name, name, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return null;
    }
}
