using System;
using System.Collections.Generic;
using System.Linq;
using Journalysis.Core.Models;

namespace Journalysis.Core.ReferenceData;

/// <summary>
/// Provides the hard-coded catalog of Revit command IDs, refreshed annually.
/// </summary>
/// <remarks>
/// The data lives in <c>RevitCommandIds.Data.cs</c> so annual updates touch only that file.
/// Duplicate IDs cause a type-initialization error, catching data-entry mistakes.
/// </remarks>
public static partial class RevitCommandIds
{
    private static readonly RevitCommandId[] Entries = CreateEntries();

    private static readonly IReadOnlyDictionary<string, RevitCommandId> ById =
        Entries.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets all command IDs in the catalog, in data-file order.</summary>
    public static IReadOnlyList<RevitCommandId> All => Entries;

    /// <summary>Gets the number of command IDs in the catalog.</summary>
    public static int Count => Entries.Length;

    /// <summary>
    /// Gets the command ID with the given string identifier (case-insensitive),
    /// or <see langword="null"/> when none is found.
    /// </summary>
    /// <param name="id">Command ID, for example <c>ID_EDIT_COPY</c>.</param>
    public static RevitCommandId? GetById(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return ById.GetValueOrDefault(id);
    }
}
