using System;
using System.Collections.Generic;
using System.Linq;

namespace Journalysis.Core.Models;

/// <summary>
/// Represents one parameter declaration from the first line of a type catalog.
/// </summary>
/// <remarks>
/// A declaration has the form <c>Parameter Name##Parameter Type##Units</c>. The three parts are
/// retained as declared, so casing and units are preserved verbatim.
/// The column-level flags are derived by <see cref="TypeCatalog"/> when this parameter belongs
/// to a catalog; standalone instances report <see langword="false"/> for both.
/// </remarks>
public sealed class TypeCatalogParameter
{
    private bool _hasIdenticalValuesInAllTypes;
    private bool _isEmptyInAllTypes;

    /// <summary>
    /// Initializes a parameter declaration.
    /// </summary>
    /// <param name="name">Parameter name, matched case-sensitively by catalog lookups.</param>
    /// <param name="parameterType">Parameter type token, for example <c>OTHER</c> or <c>LENGTH</c>.</param>
    /// <param name="units">
    /// Units token, for example <c>centimeters</c> or <c>DEGREES</c>;
    /// an empty string when the parameter declares no units.
    /// </param>
    /// <exception cref="ArgumentNullException">A required string argument is <see langword="null"/>.</exception>
    public TypeCatalogParameter(string name, string parameterType, string units)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(parameterType);
        ArgumentNullException.ThrowIfNull(units);

        Name = name;
        ParameterType = parameterType;
        Units = units;
    }

    /// <summary>
    /// Supplies this parameter's column values, one entry per type in file order, and derives
    /// the column-level flags. Called by <see cref="TypeCatalog"/> during construction.
    /// </summary>
    /// <param name="values">
    /// One entry per type: the value at this parameter's index, or <see langword="null"/> when
    /// that type line has fewer values than the declaration has parameters.
    /// </param>
    internal void Initialize(IReadOnlyList<string?> values)
    {
        var snapshot = values.ToArray();

        _isEmptyInAllTypes = snapshot.Length > 0
            && snapshot.All(value => value is null || string.IsNullOrWhiteSpace(value));

        _hasIdenticalValuesInAllTypes = snapshot.Length > 0
            && !_isEmptyInAllTypes
            && snapshot.All(value => value is not null
                && string.Equals(value, snapshot[0], StringComparison.Ordinal));
    }

    /// <summary>Gets the parameter name, matched case-sensitively by catalog lookups.</summary>
    public string Name { get; }

    /// <summary>Gets the parameter type token, for example <c>OTHER</c> or <c>LENGTH</c>.</summary>
    public string ParameterType { get; }

    /// <summary>Gets the units token; an empty string when the parameter declares no units.</summary>
    public string Units { get; }

    /// <summary>
    /// Gets whether this parameter is empty for every type in the owning catalog.
    /// </summary>
    /// <remarks>
    /// A missing value, an empty string, and a whitespace-only value all count as empty.
    /// Returns <see langword="false"/> when the catalog has no types or the parameter is not
    /// attached to a catalog.
    /// </remarks>
    public bool IsEmptyInAllTypes => _isEmptyInAllTypes;

    /// <summary>
    /// Gets whether this parameter has the same non-empty value for every type in the owning catalog.
    /// </summary>
    /// <remarks>
    /// Values are compared with <see cref="StringComparison.Ordinal"/> and are not trimmed.
    /// An all-empty column is reported by <see cref="IsEmptyInAllTypes"/> instead, so this flag
    /// is <see langword="false"/> in that case. Returns <see langword="false"/> when the catalog
    /// has no types or the parameter is not attached to a catalog.
    /// </remarks>
    public bool HasIdenticalValuesInAllTypes => _hasIdenticalValuesInAllTypes;

    /// <summary>Returns the name of the <see cref="TypeCatalogParameter"/> type.</summary>
    public override string ToString() => nameof(TypeCatalogParameter);
}
