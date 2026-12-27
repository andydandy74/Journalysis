namespace Journalysis.Core.Models;

/// <summary>
/// Represents one Revit postable command in the annual reference catalog.
/// </summary>
/// <param name="Id">
/// Integer value of the <c>Autodesk.Revit.UI.PostableCommand</c> enum member,
/// for example <c>35113</c> for <c>Wall</c>. Renamed commands may share an ID
/// across Revit versions when the old member is superseded by a new name.
/// </param>
/// <param name="Name">
/// Unique enum member name from the Revit API, for example <c>Wall</c>.
/// </param>
/// <param name="Description">
/// English description from the newest Revit API documentation in which the command
/// was observed (with a non-empty description), or an empty string when the
/// documentation provides no text.
/// </param>
/// <param name="FirstSeenInRevitVersion">
/// Earliest Revit major version in which the name was observed,
/// or <see langword="null"/> when it was already present in Revit 2015.
/// The oldest scanned documentation is Revit 2015, so an introduction in 2015
/// cannot be distinguished from an earlier one.
/// </param>
/// <param name="LastSeenInRevitVersion">
/// Most recent Revit major version in which the name was observed
/// (<c>2027</c> when it is still present in the newest tracked version).
/// </param>
public sealed record RevitPostableCommand(
    int Id,
    string Name,
    string Description,
    int? FirstSeenInRevitVersion,
    int LastSeenInRevitVersion);
