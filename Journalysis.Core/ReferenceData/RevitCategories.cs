using System;
using System.Collections.Generic;
using System.Linq;
using Journalysis.Core.Models;

namespace Journalysis.Core.ReferenceData;

/// <summary>
/// Provides the hard-coded catalog of Revit built-in categories, refreshed annually.
/// </summary>
/// <remarks>
/// The data lives in <c>RevitCategories.Data.cs</c> so annual updates touch only that file.
/// Duplicate IDs or <c>OST_</c> tokens cause a type-initialization error, catching data-entry mistakes.
/// </remarks>
public static partial class RevitCategories
{
    private static readonly RevitCategory[] Entries = CreateEntries();

    private static readonly IReadOnlyDictionary<int, RevitCategory> ById =
        Entries.ToDictionary(x => x.Id);

    private static readonly IReadOnlyDictionary<string, RevitCategory> ByBuiltInCategory =
        Entries.ToDictionary(x => x.BuiltInCategory, StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets all categories in the catalog, in data-file order.</summary>
    public static IReadOnlyList<RevitCategory> All => Entries;

    /// <summary>Gets the number of categories in the catalog.</summary>
    public static int Count => Entries.Length;

    /// <summary>
    /// Gets the category with the given shared-parameter category ID,
    /// or <see langword="null"/> when none is found.
    /// </summary>
    /// <param name="id">Negative category ID, for example <c>-2003200</c>.</param>
    public static RevitCategory? GetById(int id) => ById.GetValueOrDefault(id);

    /// <summary>
    /// Gets the category with the given <c>OST_</c> token (case-insensitive),
    /// or <see langword="null"/> when none is found.
    /// </summary>
    /// <param name="builtInCategory">Enum token, for example <c>OST_Areas</c>.</param>
    public static RevitCategory? GetByBuiltInCategory(string builtInCategory)
    {
        ArgumentNullException.ThrowIfNull(builtInCategory);
        return ByBuiltInCategory.GetValueOrDefault(builtInCategory);
    }
}
