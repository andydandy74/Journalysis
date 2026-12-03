using System;
using System.Collections.Generic;
using System.Linq;

namespace Journalysis.Core.Models;

/// <summary>
/// Represents one type definition from a type catalog: a type name followed by its parameter values.
/// </summary>
/// <remarks>
/// Values are kept in the same order as the catalog's parameter declarations. Literal characters
/// such as doubled quotes for inch marks are preserved; values are not interpreted by parameter type.
/// </remarks>
public sealed class TypeCatalogType
{
    /// <summary>Initializes a type definition.</summary>
    /// <param name="name">Type name, matched case-sensitively by catalog lookups.</param>
    /// <param name="values">Parameter values in declaration order; may be empty.</param>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="values"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="values"/> contains <see langword="null"/> entries.</exception>
    public TypeCatalogType(string name, IEnumerable<string> values)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(values);

        var snapshot = values.ToArray();
        if (snapshot.Any(x => x is null))
        {
            throw new ArgumentException("Values cannot contain null entries.", nameof(values));
        }

        Name = name;
        Values = Array.AsReadOnly(snapshot);
    }

    /// <summary>Gets the type name, matched case-sensitively by catalog lookups.</summary>
    public string Name { get; }

    /// <summary>Gets the parameter values in declaration order.</summary>
    public IReadOnlyList<string> Values { get; }

    /// <summary>Gets the number of parameter values on this type line.</summary>
    public int ValueCount => Values.Count;

    /// <summary>Returns the name of the <see cref="TypeCatalogType"/> type.</summary>
    public override string ToString() => nameof(TypeCatalogType);
}
