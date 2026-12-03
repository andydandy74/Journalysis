using System;
using System.Collections.Generic;

namespace Journalysis.Core.Models;

/// <summary>
/// Represents an assembly inferred from add-in data, API messages, or assembly-load comments.
/// </summary>
/// <remarks>
/// Instances are built from add-in data records, startup API messages, or
/// explicit assembly-load comments.
/// Related journal records may be attached by analysis correlation rules.
/// No assembly loading or file-system validation is performed.
/// </remarks>
public sealed class AddinAssembly
{
    /// <summary>
    /// Initializes an add-in assembly model from journal-reported data.
    /// </summary>
    /// <param name="name">Application or assembly name reported by the source record.</param>
    /// <param name="className">Application class name, when available.</param>
    /// <param name="path">
    /// Assembly path as reported in journal text. This may use separators and roots
    /// that do not match the current operating system.
    /// </param>
    /// <param name="version">Assembly version text, when present in the source message.</param>
    /// <param name="vendor">Vendor name text, when present.</param>
    /// <param name="vendorDetails">Vendor details text (typically parenthesized), when present.</param>
    /// <param name="initialEvent">The journal record that established this assembly record.</param>
    /// <param name="wasLoaded">Whether the add-in was loaded; false for disabled add-ins and failed manifests.</param>
    /// <param name="manifestFile">Manifest file name from add-in data, when available.</param>
    /// <param name="addinType">Add-in registration type from add-in data, when available.</param>
    /// <param name="codeSigned">Whether the add-in assembly is code-signed.</param>
    /// <param name="alwaysLoaded">Whether the add-in is configured to always load.</param>
    /// <param name="loadFailureMessage">Add-in load-failure message, when available.</param>
    /// <param name="loadTimeSeconds">Manifest-reported load time in seconds, when available.</param>
    public AddinAssembly(
        string name,
        string? className,
        string path,
        string? version,
        string? vendor,
        string? vendorDetails,
        JournalLine initialEvent,
        bool wasLoaded = false,
        string? manifestFile = null,
        AddinType? addinType = null,
        bool codeSigned = false,
        bool alwaysLoaded = false,
        string? loadFailureMessage = null,
        double? loadTimeSeconds = null)
    {
        Name = name;
        ClassName = className;
        Path = path;

        // These are paths recorded by Revit, not necessarily paths on the current OS.
        var separator = Math.Max(path.LastIndexOf('\\'), path.LastIndexOf('/'));
        Filename = path[(separator + 1)..];

        Version = version;
        Vendor = vendor;
        VendorDetails = vendorDetails;
        Events = [initialEvent];
        WasLoaded = wasLoaded;
        ManifestFile = manifestFile;
        AddinType = addinType;
        CodeSigned = codeSigned;
        AlwaysLoaded = alwaysLoaded;
        LoadFailureMessage = loadFailureMessage;
        LoadTimeSeconds = loadTimeSeconds;
    }

    /// <summary>
    /// Gets the application class name, when supplied by the source record.
    /// </summary>
    public string? ClassName { get; }

    /// <summary>
    /// Gets the add-in registration type reported by add-in data, when available.
    /// </summary>
    public AddinType? AddinType { get; }

    /// <summary>
    /// Gets a value indicating whether the add-in is configured to always load,
    /// derived from the numeric suffix of the code-signing status.
    /// </summary>
    public bool AlwaysLoaded { get; }

    /// <summary>
    /// Gets a value indicating whether the add-in assembly is code-signed.
    /// </summary>
    public bool CodeSigned { get; }

    /// <summary>
    /// Gets the journal records associated with this assembly.
    /// </summary>
    /// <remarks>
    /// Sorted by physical line number by analysis after correlation. The record
    /// passed to the constructor is included and is not necessarily the first entry.
    /// </remarks>
    public List<JournalLine> Events { get; }

    /// <summary>
    /// Gets the file name portion extracted from <see cref="Path"/>.
    /// </summary>
    public string Filename { get; internal set; }

    /// <summary>
    /// Gets or sets the application GUID when discovered from related API messages.
    /// </summary>
    public string? Guid { get; set; }

    /// <summary>
    /// Gets the add-in load-failure message reported by add-in data, when available.
    /// </summary>
    public string? LoadFailureMessage { get; }

    /// <summary>
    /// Gets the manifest-reported load time in seconds, when available.
    /// </summary>
    public double? LoadTimeSeconds { get; }

    /// <summary>
    /// Gets the manifest file name reported by add-in data, when available.
    /// </summary>
    public string? ManifestFile { get; }

    /// <summary>
    /// Gets the recorded exceptions correlated with this assembly.
    /// </summary>
    /// <remarks>
    /// Populated by analysis using the application GUID first and, when that is
    /// missing, the application name.
    /// </remarks>
    public List<RecordedException> RelatedExceptions { get; } = [];

    /// <summary>
    /// Gets the number of recorded exceptions correlated with this assembly.
    /// </summary>
    public int RelatedExceptionCount => RelatedExceptions.Count;

    /// <summary>
    /// Gets the application name from an API message or the assembly name
    /// from an assembly-load comment.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the assembly path as recorded in journal text.
    /// </summary>
    public string Path { get; internal set; }

    /// <summary>
    /// Gets a value indicating whether the assembly is from a vendor other than Autodesk.
    /// </summary>
    /// <remarks>
    /// Assigned by analysis from <see cref="Vendor"/> using a case-insensitive comparison with ADSK,
    /// and from <see cref="VendorDetails"/> using a case-insensitive prefix check for Autodesk.
    /// Either an ADSK vendor ID or vendor details starting with Autodesk makes this value false.
    /// When <see cref="Vendor"/> is missing, a correlated external event's vendor ID is used.
    /// When both vendor sources are missing, the assembly counts as third party.
    /// </remarks>
    public bool ThirdParty { get; internal set; }

    /// <summary>
    /// Gets the vendor name when available.
    /// </summary>
    /// <remarks>
    /// For assemblies discovered from load comments, the vendor is inferred as ADSK
    /// when the assembly name starts with Autodesk (case-insensitive), or when the
    /// recorded path starts with C:\Program Files\Autodesk\ but not with the
    /// C:\Program Files\Autodesk\Revit\Addins\ folder used for third-party add-ins;
    /// otherwise it is null.
    /// </remarks>
    public string? Vendor { get; }

    /// <summary>
    /// Gets optional vendor detail text when available.
    /// </summary>
    public string? VendorDetails { get; }

    /// <summary>
    /// Gets the assembly version text when available.
    /// </summary>
    public string? Version { get; }

    /// <summary>
    /// Gets a value indicating whether the add-in was loaded. Disabled add-ins
    /// and manifests with a load-failure message are reported as not loaded.
    /// </summary>
    public bool WasLoaded { get; }
}