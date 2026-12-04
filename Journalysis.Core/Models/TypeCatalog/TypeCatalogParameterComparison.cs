using System.Collections.Generic;

namespace Journalysis.Core.Models;

/// <summary>
/// One catalog's view of a parameter in a cross-catalog parameter comparison.
/// </summary>
/// <param name="CatalogIndex">Index of the catalog within the compared input sequence.</param>
/// <param name="IsPresent">Whether this catalog declares a parameter with the compared name.</param>
/// <param name="Position">Zero-based declaration index when present; otherwise <see langword="null"/>.</param>
/// <param name="DataType">Parameter type token when present; otherwise <see langword="null"/>.</param>
/// <param name="Units">Units token when present; otherwise <see langword="null"/>.</param>
public sealed record TypeCatalogParameterOccurrence(
    int CatalogIndex,
    bool IsPresent,
    int? Position,
    string? DataType,
    string? Units);

/// <summary>
/// One parameter row in a cross-catalog parameter comparison.
/// </summary>
/// <param name="Name">Parameter name matched case-sensitively across the catalogs.</param>
/// <param name="HasIdenticalPosition">
/// Whether all catalogs declaring this parameter declare it at the same zero-based index.
/// Requires at least two catalogs with the parameter; otherwise <see langword="false"/>.
/// </param>
/// <param name="HasIdenticalDataType">
/// Whether all catalogs declaring this parameter report the same data type token, compared
/// case-insensitively. Requires at least two catalogs with the parameter; otherwise false.
/// </param>
/// <param name="HasIdenticalUnit">
/// Whether all catalogs declaring this parameter report the same units token, compared
/// case-insensitively. Requires at least two catalogs with the parameter; otherwise false.
/// </param>
/// <param name="IsPresentInAllCatalogs">Whether every compared catalog declares this parameter.</param>
/// <param name="PresentCatalogCount">Number of catalogs declaring this parameter.</param>
/// <param name="Occurrences">One entry per compared catalog, in input order.</param>
public sealed record TypeCatalogParameterRow(
    string Name,
    bool HasIdenticalPosition,
    bool HasIdenticalDataType,
    bool HasIdenticalUnit,
    bool IsPresentInAllCatalogs,
    int PresentCatalogCount,
    IReadOnlyList<TypeCatalogParameterOccurrence> Occurrences);

/// <summary>
/// Result of comparing the parameter declarations of multiple type catalogs.
/// </summary>
/// <param name="ReferenceCatalogIndex">
/// Index of the catalog whose parameter order defines the row order: the catalog with the most
/// parameters present in every catalog, with ties broken by input order.
/// </param>
/// <param name="Rows">
/// One row per parameter name, in the reference catalog's order; parameters found only in
/// subsequent catalogs are appended at the end.
/// </param>
/// <param name="SharedParameterCount">Number of rows present in every catalog.</param>
/// <param name="PartiallyPresentParameterCount">Number of rows missing from at least one catalog.</param>
/// <param name="PositionDifferenceCount">
/// Number of rows declared at differing positions by at least two catalogs.
/// </param>
/// <param name="DataTypeDifferenceCount">
/// Number of rows with differing data type tokens among at least two catalogs.
/// </param>
/// <param name="UnitDifferenceCount">
/// Number of rows with differing units tokens among at least two catalogs.
/// </param>
public sealed record TypeCatalogParameterComparison(
    int ReferenceCatalogIndex,
    IReadOnlyList<TypeCatalogParameterRow> Rows,
    int SharedParameterCount,
    int PartiallyPresentParameterCount,
    int PositionDifferenceCount,
    int DataTypeDifferenceCount,
    int UnitDifferenceCount);
