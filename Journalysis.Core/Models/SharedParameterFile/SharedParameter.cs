using System;
using Journalysis.Core.ReferenceData;

namespace Journalysis.Core.Models;

/// <summary>
/// Represents one <c>*PARAM</c> entry in a shared parameter file.
/// </summary>
/// <remarks>
/// Column presence depends on the file's <c>*PARAM</c> header. Columns absent from that
/// header are represented by their default values (<see langword="false"/> for flags).
/// </remarks>
public sealed class SharedParameter
{
    private RevitCategory? _category;
    private bool _categoryInitialized;

    /// <summary>
    /// Initializes a shared parameter definition.
    /// </summary>
    /// <param name="guid">36-character GUID reported by the file.</param>
    /// <param name="name">Display name of the parameter.</param>
    /// <param name="dataType">Data type token, for example <c>TEXT</c> or <c>LENGTH</c>.</param>
    /// <param name="dataCategory">
    /// Negative built-in category ID when <paramref name="dataType"/> is <c>FAMILYTYPE</c>;
    /// otherwise <see langword="null"/>.
    /// </param>
    /// <param name="group">
    /// Group this parameter belongs to, or <see langword="null"/> when the <c>GROUP</c> value
    /// does not match a declared <c>*GROUP</c> entry.
    /// </param>
    /// <param name="visible">Whether the parameter appears in the Properties palette.</param>
    /// <param name="description">Tooltip text, when present.</param>
    /// <param name="userModifiable">Whether users can edit the value in the UI.</param>
    /// <param name="hideWhenNoValue">Whether the parameter is hidden when its value is blank.</param>
    /// <exception cref="ArgumentNullException">A required string argument is <see langword="null"/>.</exception>
    internal SharedParameter(
        string guid,
        string name,
        string dataType,
        int? dataCategory,
        SharedParameterGroup? group,
        bool visible,
        string? description,
        bool userModifiable,
        bool hideWhenNoValue)
    {
        ArgumentNullException.ThrowIfNull(guid);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(dataType);

        Guid = guid;
        Name = name;
        DataType = dataType;
        DataCategory = dataCategory;
        Group = group;
        Visible = visible;
        Description = description;
        UserModifiable = userModifiable;
        HideWhenNoValue = hideWhenNoValue;
    }

    /// <summary>
    /// Gets the catalog category resolved from <see cref="DataCategory"/>, or
    /// <see langword="null"/> when no category is specified or the ID is not in the catalog.
    /// The result is computed on first access and then cached.
    /// </summary>
    public RevitCategory? Category
    {
        get
        {
            if (!_categoryInitialized)
            {
                _category = DataCategory is { } id ? RevitCategories.GetById(id) : null;
                _categoryInitialized = true;
            }

            return _category;
        }
    }

    /// <summary>
    /// Gets the group this parameter belongs to, or <see langword="null"/> when no matching
    /// <c>*GROUP</c> entry was declared.
    /// </summary>
    public SharedParameterGroup? Group { get; }

    /// <summary>
    /// Gets the negative built-in category ID for <c>FAMILYTYPE</c> parameters,
    /// or <see langword="null"/> when no category is specified.
    /// </summary>
    public int? DataCategory { get; }

    /// <summary>Gets the data type token, for example <c>TEXT</c> or <c>LENGTH</c>.</summary>
    public string DataType { get; }

    /// <summary>Gets the tooltip text, when present.</summary>
    public string? Description { get; }

    /// <summary>Gets the 36-character GUID reported by the file.</summary>
    public string Guid { get; }

    /// <summary>Gets whether the parameter is hidden in the Properties palette when its value is blank.</summary>
    public bool HideWhenNoValue { get; }

    /// <summary>Gets the display name of the parameter.</summary>
    public string Name { get; }

    /// <summary>Gets whether users can edit the value in the UI.</summary>
    public bool UserModifiable { get; }

    /// <summary>Gets whether the parameter appears in the Properties palette.</summary>
    public bool Visible { get; }

    /// <summary>Returns the name of the <see cref="SharedParameter"/> type.</summary>
    public override string ToString() => nameof(SharedParameter);
}
