using System;
using System.Collections.Generic;
using System.Linq;
using Journalysis.Core.Models;

namespace Journalysis.Core.Analysis;

/// <summary>
/// Extracts add-in assemblies from add-in data, API messages and comments, and
/// correlates related journal records.
/// </summary>
/// <remarks>
/// Add-in data records supply manifest metadata directly. Correlation is heuristic
/// and based on parsed API message text patterns
/// (GUID, application name, command replacement IDs, and assembly path/file name).
/// External-event records are matched by add-in ID or add-in name.
/// Third-party updater comments are matched by assembly name.
/// </remarks>
internal static class AddinAssemblyAnalyzer
{
    /// <summary>
    /// Finds add-in assemblies from add-in data records, API messages, and
    /// assembly-load comments, and attaches correlated events.
    /// </summary>
    /// <param name="journal">Parsed journal to analyze.</param>
    /// <returns>A read-only list of discovered assemblies in initial-event order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="journal"/> is <see langword="null"/>.</exception>
    internal static IReadOnlyList<AddinAssembly> GetAddinAssemblies(Journal journal)
    {
        ArgumentNullException.ThrowIfNull(journal);

        var assemblies = new List<AddinAssembly>();
        assemblies.AddRange(GetAddinAssembliesFromAddinData(journal));
        GetAddinAssembliesFromApiMessages(journal, assemblies);
        GetAddinAssembliesFromComments(journal, assemblies);

        // Order while Events[0] is still the discovery record; correlation and
        // the sort below mutate these same instances in place.
        var ordered = assemblies
            .OrderBy(assembly => assembly.Events[0].Index)
            .ToArray();

        CorrelateEvents(journal, ordered);
        CorrelateAddinData(journal, ordered);

        foreach (var assembly in ordered)
        {
            assembly.Events.Sort((left, right) => left.Number.CompareTo(right.Number));
        }

        return Array.AsReadOnly(ordered);
    }

    /// <summary>
    /// Discovers add-in assemblies from disabled-add-in and loaded-add-in data records.
    /// </summary>
    /// <param name="journal">Parsed journal to analyze.</param>
    /// <returns>Assemblies discovered from add-in data records.</returns>
    private static IReadOnlyList<AddinAssembly> GetAddinAssembliesFromAddinData(Journal journal)
    {
        var assemblies = new List<AddinAssembly>();

        foreach (var record in journal.GetLines<JournalAddinDataLine>())
        {
            if (record.Type is not (JournalAddinDataType.DisabledAddin or JournalAddinDataType.LoadedAddin))
            {
                continue;
            }

            var assembly = TryReadAddinAssemblyFromAddinData(record);
            if (assembly is not null)
            {
                assemblies.Add(assembly);
            }
        }

        return assemblies.AsReadOnly();
    }

    /// <summary>
    /// Discovers add-in assemblies from startup API messages, attaching messages
    /// that describe an already-discovered assembly to that assembly instead.
    /// </summary>
    /// <param name="journal">Parsed journal to analyze.</param>
    /// <param name="assemblies">Assemblies discovered so far, updated in place.</param>
    private static void GetAddinAssembliesFromApiMessages(
        Journal journal,
        List<AddinAssembly> assemblies)
    {
        foreach (var message in journal.GetLines<JournalApiMessageLine>())
        {
            var assembly = TryReadAddinAssemblyFromApiMessage(message);
            if (assembly is not null)
            {
                var owner = FindExistingAssembly(assembly, assemblies);
                if (owner is null)
                {
                    assemblies.Add(assembly);
                }
                else
                {
                    AttachDiscoveryEvent(owner, message, assembly);
                }
            }
        }
    }

    /// <summary>
    /// Discovers assemblies from comments that explicitly report an assembly load,
    /// attaching comments that describe an already-discovered assembly to that assembly.
    /// </summary>
    /// <param name="journal">Parsed journal to analyze.</param>
    /// <param name="assemblies">Assemblies discovered so far, updated in place.</param>
    private static void GetAddinAssembliesFromComments(
        Journal journal,
        List<AddinAssembly> assemblies)
    {
        foreach (var comment in journal.GetLines<JournalCommentLine>())
        {
            var assembly = TryReadAddinAssemblyFromComment(comment);
            if (assembly is not null)
            {
                var owner = FindExistingAssembly(assembly, assemblies);
                if (owner is null)
                {
                    assemblies.Add(assembly);
                }
                else
                {
                    AttachDiscoveryEvent(owner, comment, assembly);
                }
            }
        }
    }

    /// <summary>
    /// Finds the assembly that a parsed discovery record describes, preferring
    /// class name and file name over display name and path.
    /// </summary>
    /// <param name="candidate">Assembly parsed from the discovery record.</param>
    /// <param name="assemblies">Assemblies discovered so far.</param>
    /// <returns>The matching assembly, or <see langword="null"/> when none matches.</returns>
    /// <remarks>
    /// Comparisons are exact and case-insensitive. Substring matching is avoided so
    /// satellite assemblies such as Foo.resources.dll are not merged with Foo.dll.
    /// </remarks>
    private static AddinAssembly? FindExistingAssembly(
        AddinAssembly candidate,
        IReadOnlyList<AddinAssembly> assemblies)
    {
        if (!string.IsNullOrWhiteSpace(candidate.ClassName))
        {
            var byClass = assemblies.FirstOrDefault(assembly =>
                string.Equals(
                    assembly.ClassName, candidate.ClassName, StringComparison.OrdinalIgnoreCase));

            if (byClass is not null)
            {
                return byClass;
            }
        }

        if (!string.IsNullOrWhiteSpace(candidate.Filename))
        {
            var byFilename = assemblies.FirstOrDefault(assembly =>
                string.Equals(
                    assembly.Filename, candidate.Filename, StringComparison.OrdinalIgnoreCase));

            if (byFilename is not null)
            {
                return byFilename;
            }
        }

        var byName = assemblies.FirstOrDefault(assembly =>
            string.Equals(assembly.Name, candidate.Name, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(assembly.ClassName, candidate.Name, StringComparison.OrdinalIgnoreCase));

        if (byName is not null)
        {
            return byName;
        }

        return !string.IsNullOrWhiteSpace(candidate.Path)
            ? assemblies.FirstOrDefault(assembly =>
                string.Equals(assembly.Path, candidate.Path, StringComparison.OrdinalIgnoreCase))
            : null;
    }

    /// <summary>
    /// Attaches a discovery record to an existing assembly and fills its path
    /// when the discovery record did not supply one.
    /// </summary>
    private static void AttachDiscoveryEvent(
        AddinAssembly owner,
        JournalLine record,
        AddinAssembly candidate)
    {
        if (!owner.Events.Contains(record))
        {
            owner.Events.Add(record);
        }

        if (string.IsNullOrEmpty(owner.Path) &&
            !string.IsNullOrWhiteSpace(candidate.Path))
        {
            owner.Path = candidate.Path;
            owner.Filename = candidate.Filename;
        }
    }

    /// <summary>
    /// Attaches all correlated journal records to the discovered assemblies.
    /// </summary>
    /// <param name="journal">Parsed journal to analyze.</param>
    /// <param name="assemblies">Discovered assemblies to update.</param>
    private static void CorrelateEvents(Journal journal, IReadOnlyList<AddinAssembly> assemblies)
    {
        CorrelateApiMessages(journal, assemblies);
        CorrelateExternalEvents(journal, assemblies);
        CorrelateComments(journal, assemblies);
    }

    /// <summary>
    /// Attaches add-in data records that were not consumed as discovery records
    /// (updater and unrecognized records) to the assembly with the matching add-in ID.
    /// </summary>
    /// <param name="journal">Parsed journal to analyze.</param>
    /// <param name="assemblies">Discovered assemblies to update.</param>
    private static void CorrelateAddinData(Journal journal, IReadOnlyList<AddinAssembly> assemblies)
    {
        foreach (var record in journal.GetLines<JournalAddinDataLine>())
        {
            if (record.Type is JournalAddinDataType.DisabledAddin or JournalAddinDataType.LoadedAddin ||
                string.IsNullOrWhiteSpace(record.AddInId))
            {
                continue;
            }

            var owner = assemblies.FirstOrDefault(assembly =>
                string.Equals(assembly.Guid, record.AddInId, StringComparison.OrdinalIgnoreCase));

            if (owner is not null && !owner.Events.Contains(record))
            {
                owner.Events.Add(record);
            }
        }
    }

    /// <summary>
    /// Attaches related registration, command, and exception API messages.
    /// </summary>
    /// <param name="journal">Parsed journal to analyze.</param>
    /// <param name="assemblies">Discovered assemblies to update.</param>
    private static void CorrelateApiMessages(Journal journal, IReadOnlyList<AddinAssembly> assemblies)
    {
        var messages = journal.GetLines<JournalApiMessageLine>();
        var replacedCommands = new Dictionary<string, AddinAssembly>(StringComparer.Ordinal);

        foreach (var message in messages)
        {
            var text = message.MessageText;
            if (string.IsNullOrEmpty(text))
            {
                continue;
            }

            AddinAssembly? owner = null;

            if (text.StartsWith("Registering", StringComparison.Ordinal) ||
                text.StartsWith("Unregistering", StringComparison.Ordinal) ||
                text.StartsWith("API registering", StringComparison.Ordinal) ||
                text.StartsWith("API unregistering", StringComparison.Ordinal))
            {
                const string marker = "by application ";
                var markerIndex = text.LastIndexOf(marker, StringComparison.Ordinal);

                if (markerIndex < 0)
                {
                    continue;
                }

                var application = text[(markerIndex + marker.Length)..];
                var guidStart = application.LastIndexOf(" (", StringComparison.Ordinal);
                var guidEnd = application.LastIndexOf(')');

                if (guidStart < 0 || guidEnd <= guidStart + 2)
                {
                    continue;
                }

                var name = application[..guidStart];
                var guid = application[(guidStart + 2)..guidEnd];

                owner = assemblies.FirstOrDefault(assembly =>
                    string.Equals(assembly.Guid, guid, StringComparison.OrdinalIgnoreCase));

                owner ??= assemblies.FirstOrDefault(assembly =>
                    assembly.Guid is null &&
                    string.Equals(assembly.Name, name, StringComparison.Ordinal));

                if (owner is not null)
                {
                    owner.Guid ??= guid;
                }
            }
            else if (text.StartsWith("Replacing", StringComparison.Ordinal))
            {
                var name = ExtractQuotedValue(text, "from application '");
                var commandId = ExtractQuotedValue(text, "Replacing command id '");

                if (name is null || commandId is null)
                {
                    continue;
                }

                owner = assemblies.FirstOrDefault(assembly =>
                    string.Equals(assembly.Name, name, StringComparison.Ordinal));

                if (owner is not null)
                {
                    replacedCommands[commandId] = owner;
                }
            }
            else if (text.StartsWith("Restoring", StringComparison.Ordinal))
            {
                var commandId = ExtractQuotedValue(text, "Restoring command id '");

                if (commandId is not null)
                {
                    replacedCommands.TryGetValue(commandId, out owner);
                }
            }
            else if (text.StartsWith("Added pushbutton", StringComparison.Ordinal))
            {
                var separator = text.LastIndexOf(", ", StringComparison.Ordinal);
                var path = separator >= 0 ? text[(separator + 2)..] : text;

                if (path.StartsWith("assembly: ", StringComparison.Ordinal))
                {
                    path = path["assembly: ".Length..];
                }
                else if (path.StartsWith("assembly ", StringComparison.Ordinal))
                {
                    path = path["assembly ".Length..];
                }

                owner = assemblies.FirstOrDefault(assembly =>
                    string.Equals(assembly.Path, path, StringComparison.Ordinal));

                var fileName = GetJournalFileName(path);
                owner ??= assemblies.FirstOrDefault(assembly =>
                    string.Equals(assembly.Filename, fileName, StringComparison.Ordinal));
            }
            else if (text.StartsWith("System.", StringComparison.Ordinal))
            {
                const string suffix = "). Changes made by this handler are going to be discarded.";
                var suffixIndex = text.IndexOf(suffix, StringComparison.Ordinal);

                if (suffixIndex < 0)
                {
                    continue;
                }

                var precedingText = text[..suffixIndex];
                var guidStart = precedingText.LastIndexOf(" (", StringComparison.Ordinal);

                if (guidStart >= 0)
                {
                    var guid = precedingText[(guidStart + 2)..];
                    owner = assemblies.FirstOrDefault(assembly =>
                        string.Equals(assembly.Guid, guid, StringComparison.OrdinalIgnoreCase));
                }
            }

            owner?.Events.Add(message);
        }
    }

    /// <summary>
    /// Attaches external-event records to the assemblies that report them.
    /// </summary>
    /// <param name="journal">Parsed journal to analyze.</param>
    /// <param name="assemblies">Assemblies to update.</param>
    private static void CorrelateExternalEvents(
        Journal journal,
        IReadOnlyList<AddinAssembly> assemblies)
    {
        foreach (var externalEvent in journal.GetLines<JournalExternalEventLine>())
        {
            var owner = ResolveExternalEventOwner(externalEvent, assemblies);
            if (owner is null)
            {
                continue;
            }

            if (owner.Guid is null &&
                !string.IsNullOrWhiteSpace(externalEvent.AddInId))
            {
                owner.Guid = externalEvent.AddInId;
            }

            if (owner.Vendor is null &&
                !string.IsNullOrWhiteSpace(externalEvent.VendorId))
            {
                ApplyThirdPartyFlag(owner, externalEvent.VendorId);
            }

            owner.Events.Add(externalEvent);
        }
    }

    /// <summary>
    /// Resolves the assembly an external-event record belongs to, preferring
    /// add-in ID over add-in name.
    /// </summary>
    private static AddinAssembly? ResolveExternalEventOwner(
        JournalExternalEventLine externalEvent,
        IReadOnlyList<AddinAssembly> assemblies)
    {
        if (!string.IsNullOrWhiteSpace(externalEvent.AddInId))
        {
            var byId = assemblies.FirstOrDefault(assembly =>
                string.Equals(
                    assembly.Guid, externalEvent.AddInId, StringComparison.OrdinalIgnoreCase));

            if (byId is not null)
            {
                return byId;
            }
        }

        if (!string.IsNullOrWhiteSpace(externalEvent.AddInName))
        {
            return assemblies.FirstOrDefault(assembly =>
                string.Equals(
                    assembly.Name, externalEvent.AddInName, StringComparison.OrdinalIgnoreCase));
        }

        return null;
    }

    /// <summary>
    /// Attaches third-party updater comments to the assemblies that report them.
    /// </summary>
    /// <param name="journal">Parsed journal to analyze.</param>
    /// <param name="assemblies">Discovered assemblies to update.</param>
    private static void CorrelateComments(Journal journal, IReadOnlyList<AddinAssembly> assemblies)
    {
        const string prefix = "Third Party Updater '";

        foreach (var comment in journal.GetLines<JournalCommentLine>())
        {
            var text = comment.RawText;
            var nameStart = text.IndexOf(prefix, StringComparison.Ordinal);
            if (nameStart < 0)
            {
                continue;
            }

            nameStart += prefix.Length;
            // Require a closing quote so a cut-off name is not treated as valid.
            var nameEnd = text.IndexOf('\'', nameStart);
            if (nameEnd < 0 || nameEnd == nameStart)
            {
                continue;
            }

            var updaterName = text[nameStart..nameEnd].Trim();
            var owner = assemblies
                .Where(assembly => IsUpdaterOwner(updaterName, assembly.Name))
                .OrderByDescending(assembly => assembly.Name.Length)
                .FirstOrDefault();

            // An updater comment carries no path, class or vendor of its own,
            // so an unmatched one is skipped instead of creating an assembly.
            if (owner is null || owner.Events.Contains(comment))
            {
                continue;
            }

            owner.Events.Add(comment);
        }
    }

    /// <summary>
    /// Checks whether an updater name belongs to an assembly, either exactly or
    /// with the assembly name as a prefix before a colon (e.g. "App: Updater").
    /// </summary>
    private static bool IsUpdaterOwner(string updaterName, string assemblyName) =>
        string.Equals(updaterName, assemblyName, StringComparison.Ordinal) ||
        updaterName.StartsWith(assemblyName + ": ", StringComparison.Ordinal);

    /// <summary>
    /// Extracts a single-quoted value following a marker.
    /// </summary>
    /// <param name="text">Input text.</param>
    /// <param name="marker">Marker immediately preceding the quoted value.</param>
    /// <returns>Extracted value, or <see langword="null"/> when not found.</returns>
    private static string? ExtractQuotedValue(string text, string marker)
    {
        var start = text.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        start += marker.Length;
        var end = text.IndexOf('\'', start);
        return end >= start ? text[start..end] : null;
    }

    /// <summary>
    /// Extracts file name from a journal-reported path using either slash style.
    /// </summary>
    /// <param name="path">Path text from journal message.</param>
    private static string GetJournalFileName(string path)
    {
        var separator = Math.Max(path.LastIndexOf('\\'), path.LastIndexOf('/'));
        return path[(separator + 1)..];
    }

    /// <summary>
    /// Flags an assembly as third party unless its vendor is Autodesk (ADSK)
    /// or its vendor details start with Autodesk.
    /// </summary>
    /// <param name="assembly">Assembly to update.</param>
    /// <param name="vendor">
    /// Vendor ID to evaluate instead of <see cref="AddinAssembly.Vendor"/>,
    /// used when only a correlated external event supplies one.
    /// </param>
    private static void ApplyThirdPartyFlag(AddinAssembly assembly, string? vendor = null)
    {
        vendor ??= assembly.Vendor;

        assembly.ThirdParty =
            !string.Equals(vendor, "ADSK", StringComparison.OrdinalIgnoreCase) &&
            assembly.VendorDetails?.StartsWith("Autodesk", StringComparison.OrdinalIgnoreCase) != true;
    }

    /// <summary>
    /// Attempts to create an <see cref="AddinAssembly"/> from an add-in data record.
    /// </summary>
    /// <param name="record">Add-in data record to inspect.</param>
    /// <returns>A populated assembly model when parsing succeeds; otherwise <see langword="null"/>.</returns>
    private static AddinAssembly? TryReadAddinAssemblyFromAddinData(JournalAddinDataLine record)
    {
        var name = GetAttribute(record, "AddInName");
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var vendor = GetAttribute(record, "CommandVendorId");
        if (record.Type == JournalAddinDataType.DisabledAddin)
        {
            vendor = vendor?.Replace(" 1", string.Empty, StringComparison.Ordinal);
        }

        var loadFailureMessage = GetAttribute(record, "AddInLoadFailureMessage");
        var (codeSigned, alwaysLoaded) = ParseCodeSigningStatus(
            GetAttribute(record, "AddInCodeSigningStatus"));

        // A disabled add-in never loads; a manifest only loads when no failure was reported.
        var wasLoaded = record.Type == JournalAddinDataType.LoadedAddin &&
            string.Equals(loadFailureMessage, "NoError", StringComparison.OrdinalIgnoreCase);

        var assembly = new AddinAssembly(
            name: name,
            className: GetAttribute(record, "CommandClassName"),
            path: string.Empty,
            version: GetAttribute(record, "AddInVersion"),
            vendor: vendor,
            vendorDetails: GetAttribute(record, "CommandVendorDescription"),
            initialEvent: record,
            wasLoaded: wasLoaded,
            manifestFile: GetAttribute(record, "AddInManifest"),
            addinType: ParseAddinType(GetAttribute(record, "AddInType")),
            codeSigned: codeSigned,
            alwaysLoaded: alwaysLoaded,
            loadFailureMessage: loadFailureMessage,
            loadTimeSeconds: record.LoadTimeSeconds);

        assembly.Guid = record.AddInId;
        ApplyThirdPartyFlag(assembly);
        return assembly;
    }

    /// <summary>
    /// Attempts to create a <see cref="AddinAssembly"/> from a startup API message.
    /// </summary>
    /// <param name="message">API message candidate.</param>
    /// <returns>A populated assembly model when parsing succeeds; otherwise <see langword="null"/>.</returns>
    /// <remarks>
    /// Supports both "Starting External Application" and
    /// "Starting External DB Application" style payloads.
    /// </remarks>
    private static AddinAssembly? TryReadAddinAssemblyFromApiMessage(JournalApiMessageLine message)
    {
        var text = message.MessageText;
        if (text is null || !text.StartsWith("Starting", StringComparison.Ordinal))
        {
            return null;
        }

        var applicationMarker = text.LastIndexOf("Application: ", StringComparison.Ordinal);
        if (applicationMarker < 0 ||
            !TrySplitOnce(
                text[(applicationMarker + "Application: ".Length)..],
                ", Class: ",
                out var name,
                out var classAndVendor) ||
            !TrySplitOnce(classAndVendor, ", Vendor : ", out var className, out var vendorAndAssembly) ||
            !TrySplitOnce(vendorAndAssembly, ", Assembly: ", out var vendorText, out var assemblyText))
        {
            return null;
        }

        name = name.Trim();
        className = className.Trim();
        vendorText = vendorText.Trim();

        string path;
        string? version = null;

        if (TrySplitOnce(assemblyText, ",", out path, out var versionText))
        {
            var nextComma = versionText.IndexOf(',');
            versionText = (nextComma >= 0 ? versionText[..nextComma] : versionText).Trim();

            const string versionPrefix = "Assembly Version: ";
            version = versionText.StartsWith(versionPrefix, StringComparison.Ordinal)
                ? versionText[versionPrefix.Length..]
                : versionText;
        }
        else
        {
            path = assemblyText;
        }

        path = path.Trim();

        if (string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(className) ||
            string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var vendor = vendorText;
        string? vendorDetails = null;
        var detailsStart = vendorText.IndexOf('(');

        if (detailsStart >= 0)
        {
            vendor = vendorText[..detailsStart].Trim();
            var detailsEnd = vendorText.LastIndexOf(')');

            if (detailsEnd > detailsStart)
            {
                var details = vendorText[(detailsStart + 1)..detailsEnd].Trim();
                vendorDetails = details.Length > 0 ? details : null;
            }
        }

        if (string.IsNullOrWhiteSpace(vendor))
        {
            vendor = null;
        }

        var assembly = new AddinAssembly(
            name,
            className,
            path,
            version,
            vendor,
            vendorDetails,
            message,
            wasLoaded: true);

        ApplyThirdPartyFlag(assembly);
        return assembly;
    }

    /// <summary>
    /// Attempts to extract an assembly identity and path from an assembly-load comment.
    /// </summary>
    /// <param name="comment">Comment record to inspect.</param>
    /// <returns>
    /// A populated assembly model, or <see langword="null"/> when the expected
    /// structure or required fields are missing.
    /// </returns>
    /// <remarks>
    /// Application class and vendor information are not supplied by this comment format.
    /// Incomplete records are skipped without throwing.
    /// </remarks>
    private static AddinAssembly? TryReadAddinAssemblyFromComment(JournalCommentLine comment)
    {
        const string marker = ":< The requested assembly '";
        var markerIndex = comment.RawText.IndexOf(marker, StringComparison.Ordinal);

        if (markerIndex < 0)
        {
            return null;
        }

        var assemblyAndTail = comment.RawText[(markerIndex + marker.Length)..];

        // Require the expected structure so unrelated quoted comment text is not
        // mistaken for an assembly identity or file path.
        if (!TrySplitOnce(
                assemblyAndTail,
                "' was loaded to the context '",
                out var identity,
                out var contextAndPath) ||
            !TrySplitOnce(
                contextAndPath,
                "' from '",
                out _,
                out var pathAndTail))
        {
            return null;
        }

        // A closing quote is required: otherwise a cut-off path could look valid.
        var pathEnd = pathAndTail.IndexOf('\'');
        if (pathEnd < 0)
        {
            return null;
        }

        var path = pathAndTail[..pathEnd].Trim();
        var identityParts = identity.Split(',');
        var name = identityParts[0].Trim();

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        string? version = null;

        foreach (var part in identityParts.Skip(1))
        {
            const string versionPrefix = "Version=";
            var attribute = part.Trim();

            if (!attribute.StartsWith(versionPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            var value = attribute[versionPrefix.Length..].Trim();
            version = value.Length > 0 ? value : null;
            break;
        }

        // Load comments carry no vendor metadata; infer ADSK from an Autodesk-prefixed
        // name or an Autodesk program-files path, excluding the Revit AddIns folder
        // where third-party add-ins are installed.
        const string autodeskProgramFiles = @"C:\Program Files\Autodesk\";
        const string thirdPartyAddIns = @"C:\Program Files\Autodesk\Revit\Addins\";

        var vendor =
            name.StartsWith("Autodesk", StringComparison.OrdinalIgnoreCase) ||
            (path.StartsWith(autodeskProgramFiles, StringComparison.OrdinalIgnoreCase) &&
             !path.StartsWith(thirdPartyAddIns, StringComparison.OrdinalIgnoreCase))
                ? "ADSK"
                : null;

        var assembly = new AddinAssembly(
            name: name,
            className: null,
            path: path,
            version: version,
            vendor: vendor,
            vendorDetails: null,
            initialEvent: comment,
            wasLoaded: true);

        ApplyThirdPartyFlag(assembly);
        return assembly;
    }

    /// <summary>
    /// Reads a non-empty add-in data attribute.
    /// </summary>
    private static string? GetAttribute(JournalAddinDataLine record, string key) =>
        record.Attributes.TryGetValue(key, out var value) && value.Length > 0 ? value : null;

    /// <summary>
    /// Maps raw add-in type text to <see cref="AddinType"/>.
    /// </summary>
    private static AddinType? ParseAddinType(string? text) => text?.Trim() switch
    {
        var value when string.Equals(value, nameof(AddinType.ExternalApplication), StringComparison.OrdinalIgnoreCase) => AddinType.ExternalApplication,
        var value when string.Equals(value, nameof(AddinType.ExternalCommand), StringComparison.OrdinalIgnoreCase) => AddinType.ExternalCommand,
        _ => null
    };

    /// <summary>
    /// Reads code-signing status text such as "Unsigned 1" into its two flags.
    /// </summary>
    private static (bool CodeSigned, bool AlwaysLoaded) ParseCodeSigningStatus(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return (false, false);
        }

        var codeSigned = text.StartsWith("Signed", StringComparison.OrdinalIgnoreCase);
        var alwaysLoaded = false;
        var numberStart = text.LastIndexOf(' ') + 1;

        if (numberStart < text.Length &&
            int.TryParse(text[numberStart..], out var number))
        {
            alwaysLoaded = number == 1;
        }

        return (codeSigned, alwaysLoaded);
    }

    /// <summary>
    /// Splits text on the first occurrence of a separator.
    /// </summary>
    /// <param name="text">Input text.</param>
    /// <param name="separator">Separator to locate.</param>
    /// <param name="before">Text before separator when found.</param>
    /// <param name="after">Text after separator when found.</param>
    /// <returns><see langword="true"/> when separator is found; otherwise <see langword="false"/>.</returns>
    private static bool TrySplitOnce(
        string text,
        string separator,
        out string before,
        out string after)
    {
        var index = text.IndexOf(separator, StringComparison.Ordinal);
        if (index < 0)
        {
            before = string.Empty;
            after = string.Empty;
            return false;
        }

        before = text[..index];
        after = text[(index + separator.Length)..];
        return true;
    }
}