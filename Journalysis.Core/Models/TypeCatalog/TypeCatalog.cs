using System;
using System.Collections.Generic;
using System.Linq;

namespace Journalysis.Core.Models;

/// <summary>
/// Represents a parsed Revit family type catalog: a TXT file that lists the types available for a family.
/// </summary>
/// <remarks>
/// The first line of a type catalog declares the delimiter followed by one or more parameter
/// declarations; every following line declares one type and its parameter values. The constructor
/// snapshots the supplied parameters and types, preserving file order. Only structured values are
/// retained; original lines and formatting are not kept. Each parameter's column-level flags are
/// derived from its values across all types at construction time.
/// </remarks>
/// <example>
/// <code>
/// ,Manufacturer##other##,Length##length##centimeters,Width##length##centimeters,Height##length##centimeters
/// MA36x30,Revit,36.5,2.75,30
/// MA40x24,Revit,40.5,3.25,24
/// </code>
/// </example>
public sealed class TypeCatalog
{
    /// <summary>
    /// Initializes a parsed type catalog.
    /// </summary>
    /// <param name="delimiter">
    /// The character separating parameter declarations and values, taken from the first character of the first line.
    /// </param>
    /// <param name="parameters">Parameter declarations in file order.</param>
    /// <param name="types">Type definitions in file order.</param>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> or <paramref name="types"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="parameters"/> or <paramref name="types"/> contains <see langword="null"/> entries.
    /// </exception>
    public TypeCatalog(char delimiter, IEnumerable<TypeCatalogParameter> parameters, IEnumerable<TypeCatalogType> types)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(types);

        var parameterSnapshot = parameters.ToArray();
        var typeSnapshot = types.ToArray();

        if (parameterSnapshot.Any(x => x is null))
        {
            throw new ArgumentException("Parameters cannot contain null entries.", nameof(parameters));
        }

        if (typeSnapshot.Any(x => x is null))
        {
            throw new ArgumentException("Types cannot contain null entries.", nameof(types));
        }

        for (var i = 0; i < parameterSnapshot.Length; i++)
        {
            var column = new string?[typeSnapshot.Length];
            for (var j = 0; j < typeSnapshot.Length; j++)
            {
                column[j] = i < typeSnapshot[j].Values.Count ? typeSnapshot[j].Values[i] : null;
            }

            parameterSnapshot[i].Initialize(column);
        }

        Delimiter = delimiter;
        Parameters = Array.AsReadOnly(parameterSnapshot);
        Types = Array.AsReadOnly(typeSnapshot);
    }

    /// <summary>Gets the delimiter shared by the declaration line and the type lines.</summary>
    public char Delimiter { get; }

    /// <summary>Gets the parameter declarations in file order.</summary>
    public IReadOnlyList<TypeCatalogParameter> Parameters { get; }

    /// <summary>Gets the number of parameters declared in the catalog.</summary>
    public int ParameterCount => Parameters.Count;

    /// <summary>Gets the type definitions in file order.</summary>
    public IReadOnlyList<TypeCatalogType> Types { get; }

    /// <summary>Gets the number of types defined in the catalog.</summary>
    public int TypeCount => Types.Count;

    /// <summary>Gets the number of parameters that are empty in all types.</summary>
    public int EmptyParameterCount => Parameters.Count(parameter => parameter.IsEmptyInAllTypes);

    /// <summary>Gets the number of parameters that have identical values in all types.</summary>
    public int IdenticalParameterCount => Parameters.Count(parameter => parameter.HasIdenticalValuesInAllTypes);

    /// <summary>
    /// Gets the first parameter declaration with the specified name, or <see langword="null"/> when none is found.
    /// Parameter names in a type catalog are case sensitive.
    /// </summary>
    /// <param name="name">Parameter name to search for.</param>
    public TypeCatalogParameter? GetParameterByName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Parameters.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.Ordinal));
    }

    /// <summary>
    /// Gets the first type with the specified name, or <see langword="null"/> when none is found.
    /// </summary>
    /// <param name="name">Type name to search for, compared case-sensitively.</param>
    public TypeCatalogType? GetTypeByName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Types.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.Ordinal));
    }

    /// <summary>
    /// Gets the value of a parameter for a named type, or <see langword="null"/> when the type or
    /// parameter is missing, or the type line has fewer values than the declaration has parameters.
    /// </summary>
    /// <param name="typeName">Name of the type to look up.</param>
    /// <param name="parameterName">Name of the parameter declaration to look up.</param>
    public string? GetValue(string typeName, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(parameterName);

        var type = GetTypeByName(typeName);
        if (type is null)
        {
            return null;
        }

        for (var i = 0; i < Parameters.Count; i++)
        {
            if (string.Equals(Parameters[i].Name, parameterName, StringComparison.Ordinal))
            {
                return i < type.Values.Count ? type.Values[i] : null;
            }
        }

        return null;
    }

    /// <summary>Returns the name of the <see cref="TypeCatalog"/> type.</summary>
    public override string ToString() => nameof(TypeCatalog);
}
