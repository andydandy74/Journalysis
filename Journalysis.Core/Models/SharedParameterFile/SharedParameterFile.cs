using System;
using System.Collections.Generic;
using System.Linq;

namespace Journalysis.Core.Models;

/// <summary>
/// Represents a parsed Revit shared parameter file.
/// </summary>
/// <remarks>
/// The constructor snapshots the supplied groups and parameters, preserving file order.
/// Header comment lines are kept as a single string with their line breaks preserved.
/// </remarks>
public sealed class SharedParameterFile
{
    /// <summary>
    /// Initializes a parsed shared parameter file.
    /// </summary>
    /// <param name="comments">
    /// Header comment lines joined with line breaks, or <see cref="string.Empty"/> when the file has none.
    /// </param>
    /// <param name="version">Current file format version, when available.</param>
    /// <param name="minVersion">Minimum supported file format version, when available.</param>
    /// <param name="groups">Groups in file order.</param>
    /// <param name="parameters">Parameters in file order.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="comments"/>, <paramref name="groups"/>, or <paramref name="parameters"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="groups"/> or <paramref name="parameters"/> contains <see langword="null"/> entries.
    /// </exception>
    public SharedParameterFile(
        string comments,
        int? version,
        int? minVersion,
        IEnumerable<SharedParameterGroup> groups,
        IEnumerable<SharedParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(comments);
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(parameters);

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

        Comments = comments;
        Version = version;
        MinVersion = minVersion;
        Groups = Array.AsReadOnly(groupSnapshot);
        Parameters = Array.AsReadOnly(parameterSnapshot);
    }

    /// <summary>
    /// Gets the leading comment lines, joined with line breaks and including the leading <c>#</c> markers.
    /// </summary>
    /// <remarks>An empty string is returned when the file has no leading comments.</remarks>
    public string Comments { get; }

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
