namespace Journalysis.Core.Models;

/// <summary>
/// Represents one Revit command ID in the annual reference catalog.
/// </summary>
/// <param name="Id">
/// String command identifier from Autodesk's Revit keyboard shortcut lists,
/// for example <c>ID_EDIT_COPY</c>.
/// </param>
/// <param name="Name">
/// Full English command name from the newest Revit documentation in which the ID was
/// observed, taken verbatim from the <c>CommandName</c> column (often containing
/// semicolon-separated names for the same command in different contexts).
/// </param>
/// <param name="Shortcuts">
/// Default keyboard shortcuts from the newest documentation in which the ID was observed,
/// split on <c>#</c>; empty when no default shortcut is assigned.
/// </param>
/// <param name="FirstSeenInRevitVersion">
/// Earliest Revit major version in which the ID was observed,
/// or <see langword="null"/> when it was already present in Revit 2021,
/// the oldest tracked documentation.
/// </param>
/// <param name="LastSeenInRevitVersion">
/// Most recent Revit major version in which the ID was observed,
/// or <see langword="null"/> when it is still present in the newest tracked version (2027).
/// </param>
public sealed record RevitCommandId(
    string Id,
    string Name,
    IReadOnlyList<string> Shortcuts,
    int? FirstSeenInRevitVersion,
    int? LastSeenInRevitVersion);
