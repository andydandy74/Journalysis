using System;
using System.Collections.Generic;

namespace Journalysis.Core.Models;

/// <summary>
/// Represents one <c>*GROUP</c> entry in a shared parameter file.
/// </summary>
/// <remarks>
/// Groups are created during parsing before parameters. Each parameter carries a reference
/// to its group; the group's <see cref="Parameters"/> list is materialized lazily on first access.
/// </remarks>
public sealed class SharedParameterGroup
{
    private readonly List<SharedParameter> _parameters = [];
    private IReadOnlyList<SharedParameter>? _parametersView;

    /// <summary>Initializes an empty group definition.</summary>
    /// <param name="id">Numeric group identifier referenced by parameter rows.</param>
    /// <param name="name">Display name shown in the Revit UI.</param>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    internal SharedParameterGroup(int id, string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        Id = id;
        Name = name;
    }

    /// <summary>Appends a parameter that belongs to this group.</summary>
    /// <param name="parameter">The parameter to append.</param>
    /// <exception cref="ArgumentNullException"><paramref name="parameter"/> is <see langword="null"/>.</exception>
    internal void AddParameter(SharedParameter parameter)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        _parameters.Add(parameter);
    }

    /// <summary>Gets the numeric group identifier referenced by parameter rows.</summary>
    public int Id { get; }

    /// <summary>Gets the display name shown in the Revit UI.</summary>
    public string Name { get; }

    /// <summary>
    /// Gets the parameters assigned to this group, in file order.
    /// The read-only view is built on first access.
    /// </summary>
    public IReadOnlyList<SharedParameter> Parameters => _parametersView ??= _parameters.AsReadOnly();

    /// <summary>Gets the number of parameters assigned to this group.</summary>
    public int ParameterCount => Parameters.Count;

    /// <summary>Gets whether any parameters are assigned to this group.</summary>
    /// <remarks>Equivalent to <see cref="ParameterCount"/> &gt; 0.</remarks>
    public bool HasParameters => Parameters.Count > 0;

    /// <summary>Returns the name of the <see cref="SharedParameterGroup"/> type.</summary>
    public override string ToString() => nameof(SharedParameterGroup);
}
