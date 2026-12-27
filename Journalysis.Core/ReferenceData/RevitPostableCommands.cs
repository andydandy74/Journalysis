using System;
using System.Collections.Generic;
using System.Linq;
using Journalysis.Core.Models;

namespace Journalysis.Core.ReferenceData;

/// <summary>
/// Provides the hard-coded catalog of Revit postable commands, refreshed annually.
/// </summary>
/// <remarks>
/// The data lives in <c>RevitPostableCommands.Data.cs</c> so annual updates touch only that file.
/// Only commands documented in Revit 2025-2027 are included, so every ID is known.
/// Duplicate names cause a type-initialization error, catching data-entry mistakes.
/// Renamed commands can share an ID, so Id lookup returns the newest name for that ID.
/// </remarks>
public static partial class RevitPostableCommands
{
    private static readonly RevitPostableCommand[] Entries = CreateEntries();

    private static readonly IReadOnlyDictionary<string, RevitPostableCommand> ByName =
        Entries.ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);

    private static readonly IReadOnlyDictionary<int, RevitPostableCommand> ById =
        Entries.GroupBy(x => x.Id)
            .ToDictionary(g => g.Key, g => g.MaxBy(x => x.LastSeenInRevitVersion)!);

    /// <summary>Gets all postable commands in the catalog, in data-file order.</summary>
    public static IReadOnlyList<RevitPostableCommand> All => Entries;

    /// <summary>Gets the number of postable commands in the catalog.</summary>
    public static int Count => Entries.Length;

    /// <summary>
    /// Gets the command with the most recent <see cref="RevitPostableCommand.LastSeenInRevitVersion"/>
    /// for the given enum value, or <see langword="null"/> when none is found.
    /// </summary>
    /// <param name="id">Enum value, for example <c>35113</c>.</param>
    public static RevitPostableCommand? GetById(int id) => ById.GetValueOrDefault(id);

    /// <summary>
    /// Gets the command with the given enum member name (case-insensitive),
    /// or <see langword="null"/> when none is found.
    /// </summary>
    /// <param name="name">Enum member name, for example <c>Wall</c>.</param>
    public static RevitPostableCommand? GetByName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return ByName.GetValueOrDefault(name);
    }
}
