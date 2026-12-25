using System;
using System.Collections.Generic;
using System.Linq;

namespace Journalysis.Core.Models;

/// <summary>
/// Represents one <c>*GROUP</c> entry in a shared parameter file.
/// </summary>
/// <remarks>
/// The supplied parameter sequence is materialized during construction and holds the
/// parameters whose <see cref="SharedParameter.GroupId"/> matches <see cref="Id"/>.
/// </remarks>
public sealed class SharedParameterGroup
{
    /// <summary>Initializes an empty group definition.</summary>
    /// <param name="id">Numeric group identifier referenced by parameter rows.</param>
    /// <param name="name">Display name shown in the Revit UI.</param>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    public SharedParameterGroup(int id, string name)
        : this(id, name, [])
    {
    }

    /// <summary>Initializes a group definition with its member parameters.</summary>
    /// <param name="id">Numeric group identifier referenced by parameter rows.</param>
    /// <param name="name">Display name shown in the Revit UI.</param>
    /// <param name="parameters">
    /// Parameters whose <see cref="SharedParameter.GroupId"/> matches <paramref name="id"/>.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="name"/> or <paramref name="parameters"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="parameters"/> contains <see langword="null"/> entries.</exception>
    public SharedParameterGroup(int id, string name, IEnumerable<SharedParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(parameters);

        var snapshot = parameters.ToArray();
        if (snapshot.Any(x => x is null))
        {
            throw new ArgumentException("Parameters cannot contain null entries.", nameof(parameters));
        }

        Id = id;
        Name = name;
        Parameters = Array.AsReadOnly(snapshot);
    }

    /// <summary>Gets the numeric group identifier referenced by <see cref="SharedParameter.GroupId"/>.</summary>
    public int Id { get; }

    /// <summary>Gets the display name shown in the Revit UI.</summary>
    public string Name { get; }

    /// <summary>Gets the parameters assigned to this group, in file order.</summary>
    public IReadOnlyList<SharedParameter> Parameters { get; }

    /// <summary>Gets the number of parameters assigned to this group.</summary>
    public int ParameterCount => Parameters.Count;

    /// <summary>Gets whether any parameters are assigned to this group.</summary>
    /// <remarks>Equivalent to <see cref="ParameterCount"/> &gt; 0.</remarks>
    public bool HasParameters => Parameters.Count > 0;

    /// <summary>Returns the name of the <see cref="SharedParameterGroup"/> type.</summary>
    public override string ToString() => nameof(SharedParameterGroup);
}
