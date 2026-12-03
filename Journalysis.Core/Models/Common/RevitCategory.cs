namespace Journalysis.Core.Models;

/// <summary>
/// Represents one Revit built-in category in the annual reference catalog.
/// </summary>
/// <param name="Id">
/// Negative numeric identifier used by shared parameter files, for example <c>-2003200</c>.
/// </param>
/// <param name="BuiltInCategory">
/// Unique <c>OST_</c> token from the Revit API, for example <c>OST_Areas</c>.
/// </param>
/// <param name="Name">
/// Display name of the category. Currently auto-generated from <see cref="BuiltInCategory"/>
/// and awaiting replacement with the authoritative Revit UI names.
/// </param>
/// <param name="FirstSeenInRevitVersion">
/// Earliest Revit major version in which the category was observed,
/// or <see langword="null"/> when the category was introduced sometime before Revit 2016.
/// The oldest scanned documentation is Revit 2015, so an introduction in 2015
/// cannot be distinguished from an earlier one.
/// </param>
/// <param name="LastSeenInRevitVersion">
/// Most recent Revit major version in which the category was observed,
/// or <see langword="null"/> when it is still present in the newest tracked version.
/// </param>
/// <remarks>At least one of the version fields is expected to be populated.</remarks>
public sealed record RevitCategory(
    int Id,
    string BuiltInCategory,
    string Name,
    int? FirstSeenInRevitVersion,
    int? LastSeenInRevitVersion);
