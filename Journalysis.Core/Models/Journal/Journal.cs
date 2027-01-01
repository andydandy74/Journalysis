using System;
using System.Collections.Generic;
using System.Linq;
using Journalysis.Core.Analysis;

namespace Journalysis.Core.Models;

/// <summary>
/// Represents a parsed Revit journal and exposes analysis-oriented query helpers.
/// </summary>
/// <remarks>
/// The constructor snapshots the provided line collection and assigns each line's
/// <see cref="JournalLine.Journal"/> and <see cref="JournalLine.Index"/> values.
/// Line order is preserved as parsed.
/// </remarks>
public sealed class Journal
{
    /// <summary>
    /// Initializes a parsed journal instance from parser output and extracted metadata.
    /// </summary>
    /// <param name="lines">Parsed logical journal records in encounter order.</param>
    /// <param name="version">Revit version extracted from directives, when available.</param>
    /// <param name="user">Username extracted from directives, when available.</param>
    /// <param name="blockCount">Total number of timestamp-delimited blocks.</param>
    /// <param name="path">
    /// Journal path recorded in journal comments. This may differ from the physical
    /// file path used during parsing.
    /// </param>
    /// <param name="build">Revit build token extracted from build metadata, when available.</param>
    /// <param name="branch">Revit branch token extracted from build metadata, when available.</param>
    /// <param name="release">Revit release token extracted from build metadata, when available.</param>
    /// <param name="machine">Machine name extracted from journal comments, when available.</param>
    /// <param name="osVersion">OS version extracted from system-information sections, when available.</param>
    /// <param name="initialRamAvailable">Available RAM from the initial memory-metrics line, when available.</param>
    /// <param name="initialRamUsed">Used RAM from the initial memory-metrics line, when available.</param>
    /// <param name="initialRamPeak">Peak RAM from the initial memory-metrics line, when available.</param>
    /// <param name="initialVmAvailable">Available virtual memory from the initial memory-metrics line, when available.</param>
    /// <param name="initialVmUsed">Used virtual memory from the initial memory-metrics line, when available.</param>
    /// <param name="initialVmPeak">Peak virtual memory from the initial memory-metrics line, when available.</param>
    /// <param name="parsingErrors">
    /// Recoverable parsing errors associated with the supplied records,
    /// or <see langword="null"/> when no errors were reported.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="lines"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="lines"/> contains null entries, duplicate object instances,
    /// line instances already assigned to a different journal, or when a parsing error references
    /// a line that is not part of <paramref name="lines"/>.
    /// </exception>
    public Journal(
        IReadOnlyList<JournalLine> lines,
        int? version,
        string? user,
        int blockCount,
        string? path,
        string? build,
        string? branch,
        string? release,
        string? machine,
        string? osVersion,
        int? initialRamAvailable = null,
        int? initialRamUsed = null,
        int? initialRamPeak = null,
        int? initialVmAvailable = null,
        int? initialVmUsed = null,
        int? initialVmPeak = null,
        IReadOnlyList<JournalParsingError>? parsingErrors = null)
    {
        ArgumentNullException.ThrowIfNull(lines);

        // Take a snapshot so later external collection changes do not affect navigation.
        var snapshot = lines.ToArray();

        if (snapshot.Any(line => line is null))
        {
            throw new ArgumentException("Journal lines cannot contain null entries.", nameof(lines));
        }

        if (snapshot.Distinct(ReferenceEqualityComparer.Instance).Count() != snapshot.Length)
        {
            throw new ArgumentException("The same line instance cannot appear more than once.", nameof(lines));
        }

        if (snapshot.Any(line => line.Journal is not null))
        {
            throw new ArgumentException("A line cannot belong to more than one journal.", nameof(lines));
        }

        // Snapshot diagnostics as well so later external collection changes do not affect this journal.
        var parsingErrorSnapshot = parsingErrors?.ToArray() ?? Array.Empty<JournalParsingError>();

        if (parsingErrorSnapshot.Any(error => error is null))
        {
            throw new ArgumentException("Parsing errors cannot contain null entries.", nameof(parsingErrors));
        }

        if (parsingErrorSnapshot.Any(error =>
                !snapshot.Any(line => ReferenceEquals(line, error.JournalLine))))
        {
            throw new ArgumentException(
                "Every parsing error must reference a line that belongs to this journal.",
                nameof(parsingErrors));
        }

        Lines = Array.AsReadOnly(snapshot);
        ParsingErrors = Array.AsReadOnly(parsingErrorSnapshot);

        Version = version;
        User = user;
        BlockCount = blockCount;
        Path = path;
        Build = build;
        Branch = branch;
        Release = release;
        Machine = machine;
        OsVersion = osVersion;
        InitialRamAvailable = initialRamAvailable;
        InitialRamUsed = initialRamUsed;
        InitialRamPeak = initialRamPeak;
        InitialVmAvailable = initialVmAvailable;
        InitialVmUsed = initialVmUsed;
        InitialVmPeak = initialVmPeak;

        for (var index = 0; index < snapshot.Length; index++)
        {
            snapshot[index].Index = index;
            snapshot[index].Journal = this;
        }
    }

    private IReadOnlyList<JournalApiMessageLine>? _apiErrors;
    private DateTime? _date;
    private bool _dateInitialized;
    private int? _finalGdiObjectsAvailable;
    private bool _finalGdiObjectsAvailableInitialized;
    private int? _finalGdiObjectsUsed;
    private bool _finalGdiObjectsUsedInitialized;
    private int? _finalGdiObjectsUser;
    private bool _finalGdiObjectsUserInitialized;
    private int? _finalRamAvailable;
    private bool _finalRamAvailableInitialized;
    private int? _finalRamUsed;
    private bool _finalRamUsedInitialized;
    private int? _finalVmAvailable;
    private bool _finalVmAvailableInitialized;
    private int? _finalVmUsed;
    private bool _finalVmUsedInitialized;
    private int _firstChanceExceptionCount;
    private bool _firstChanceExceptionCountInitialized;
    private GuiResourceTimeline? _guiResourceTimeline;
    private int? _initialGdiObjectsAvailable;
    private bool _initialGdiObjectsAvailableInitialized;
    private int? _initialGdiObjectsUsed;
    private bool _initialGdiObjectsUsedInitialized;
    private int? _initialGdiObjectsUser;
    private bool _initialGdiObjectsUserInitialized;
    private bool? _isInPlaybackMode;
    private LinkedAnalysisResult? _assemblyExceptionAnalysis;
    private IReadOnlyList<LoadedModel>? _loadedModels;
    private MemoryMetricsTimeline? _memoryMetricsTimeline;
    private int? _maxGdiObjectsUsed;
    private bool _maxGdiObjectsUsedInitialized;
    private int? _maxGdiObjectsUser;
    private bool _maxGdiObjectsUserInitialized;
    private int? _minGdiObjectsAvailable;
    private bool _minGdiObjectsAvailableInitialized;
    private int? _maxRamPeak;
    private bool _maxRamPeakInitialized;
    private int? _maxRamUsed;
    private bool _maxRamUsedInitialized;
    private int? _maxVmPeak;
    private bool _maxVmPeakInitialized;
    private int? _maxVmUsed;
    private bool _maxVmUsedInitialized;
    private int? _minRamAvailable;
    private bool _minRamAvailableInitialized;
    private int? _minVmAvailable;
    private bool _minVmAvailableInitialized;
    private TimeSpan? _sessionTime;
    private bool _sessionTimeInitialized;
    private TimeSpan? _startupTime;
    private bool _startupTimeInitialized;
    private IReadOnlyList<JournalLine>? _unknownEnumValueLines;
    private bool? _wasPlaybackInterrupted;
    private bool? _wasSessionTerminatedProperly;
    private IReadOnlyList<WorksharingSession>? _worksharingSessions;

    /// <summary>
    /// Gets the number of API error messages in the journal.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public int ApiErrorCount => ApiErrors.Count;

    /// <summary>
    /// Gets API error messages inferred from journal records.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public IReadOnlyList<JournalApiMessageLine> ApiErrors =>
        _apiErrors ??= GetLines<JournalApiMessageLine>(line => line.IsError);

    /// <summary>
    /// Gets the total number of timestamp-delimited blocks found during parsing.
    /// </summary>
    public int BlockCount { get; }

    /// <summary>
    /// Gets the parsed branch token, when available.
    /// </summary>
    public string? Branch { get; }

    /// <summary>
    /// Gets the parsed build token, when available.
    /// </summary>
    public string? Build { get; }

    /// <summary>
    /// Gets the journal timestamp from block 1.
    /// The value is computed on first access and then cached,
    /// including when the result is <see langword="null"/>.
    /// </summary>
    public DateTime? Date
    {
        get
        {
            if (!_dateInitialized)
            {
                _date = GetDateTimeByBlock(1);
                _dateInitialized = true;
            }

            return _date;
        }
    }

    /// <summary>
    /// Gets the last available-GDI-objects count recorded in a GUI resource-usage record,
    /// computed on first access and cached. Null when no record reports it.
    /// </summary>
    public int? FinalGdiObjectsAvailable
    {
        get
        {
            if (!_finalGdiObjectsAvailableInitialized)
            {
                _finalGdiObjectsAvailable = Lines.OfType<JournalGuiResourceUsageLine>()
                    .Select(line => line.Available)
                    .LastOrDefault(value => value.HasValue);

                _finalGdiObjectsAvailableInitialized = true;
            }

            return _finalGdiObjectsAvailable;
        }
    }

    /// <summary>
    /// Gets the last used-GDI-objects count recorded in a GUI resource-usage record,
    /// computed on first access and cached. Null when no record reports it.
    /// </summary>
    public int? FinalGdiObjectsUsed
    {
        get
        {
            if (!_finalGdiObjectsUsedInitialized)
            {
                _finalGdiObjectsUsed = Lines.OfType<JournalGuiResourceUsageLine>()
                    .Select(line => line.Used)
                    .LastOrDefault(value => value.HasValue);

                _finalGdiObjectsUsedInitialized = true;
            }

            return _finalGdiObjectsUsed;
        }
    }

    /// <summary>
    /// Gets the last used-User-objects count recorded in a GUI resource-usage record,
    /// computed on first access and cached. Null when no record reports it.
    /// </summary>
    public int? FinalGdiObjectsUser
    {
        get
        {
            if (!_finalGdiObjectsUserInitialized)
            {
                _finalGdiObjectsUser = Lines.OfType<JournalGuiResourceUsageLine>()
                    .Select(line => line.User)
                    .LastOrDefault(value => value.HasValue);

                _finalGdiObjectsUserInitialized = true;
            }

            return _finalGdiObjectsUser;
        }
    }

    /// <summary>
    /// Gets the last available RAM (MB) recorded in a memory-metrics record,
    /// computed on first access and cached. Null when no record reports it.
    /// </summary>
    public int? FinalRamAvailable
    {
        get
        {
            if (!_finalRamAvailableInitialized)
            {
                _finalRamAvailable = Lines.OfType<JournalMemoryMetricsLine>()
                    .Select(line => line.RamAvailable)
                    .LastOrDefault(value => value.HasValue);

                _finalRamAvailableInitialized = true;
            }

            return _finalRamAvailable;
        }
    }

    /// <summary>
    /// Gets the last used RAM (MB) recorded in a memory-metrics record,
    /// computed on first access and cached. Null when no record reports it.
    /// </summary>
    public int? FinalRamUsed
    {
        get
        {
            if (!_finalRamUsedInitialized)
            {
                _finalRamUsed = Lines.OfType<JournalMemoryMetricsLine>()
                    .Select(line => line.RamUsed)
                    .LastOrDefault(value => value.HasValue);

                _finalRamUsedInitialized = true;
            }

            return _finalRamUsed;
        }
    }

    /// <summary>
    /// Gets the last available virtual memory (MB) recorded in a memory-metrics record,
    /// computed on first access and cached. Null when no record reports it.
    /// </summary>
    public int? FinalVmAvailable
    {
        get
        {
            if (!_finalVmAvailableInitialized)
            {
                _finalVmAvailable = Lines.OfType<JournalMemoryMetricsLine>()
                    .Select(line => line.VmAvailable)
                    .LastOrDefault(value => value.HasValue);

                _finalVmAvailableInitialized = true;
            }

            return _finalVmAvailable;
        }
    }

    /// <summary>
    /// Gets the last used virtual memory (MB) recorded in a memory-metrics record,
    /// computed on first access and cached. Null when no record reports it.
    /// </summary>
    public int? FinalVmUsed
    {
        get
        {
            if (!_finalVmUsedInitialized)
            {
                _finalVmUsed = Lines.OfType<JournalMemoryMetricsLine>()
                    .Select(line => line.VmUsed)
                    .LastOrDefault(value => value.HasValue);

                _finalVmUsedInitialized = true;
            }

            return _finalVmUsed;
        }
    }

    /// <summary>
    /// Gets the timestamp associated with a specific block.
    /// </summary>
    /// <param name="block">The block number to query.</param>
    /// <returns>
    /// The block timestamp, or <see langword="null"/> when the block is 0 or no
    /// timestamp line exists for the requested block.
    /// </returns>
    public DateTime? GetDateTimeByBlock(int block)
    {
        if (block == 0)
        {
            return null;
        }

        return GetLines<JournalTimeStampLine>()
            .FirstOrDefault(x => x.Block == block)?
            .DateTime;
    }

    /// <summary>
    /// Gets timestamps for a set of blocks.
    /// </summary>
    /// <param name="blocks">The blocks to query.</param>
    /// <returns>
    /// A timestamp snapshot for matching blocks, or <see langword="null"/> when
    /// the requested set contains block 0.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="blocks"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// Only timestamp lines with a non-null <see cref="JournalTimeStampLine.DateTime"/>
    /// are returned.
    /// </remarks>
    public IReadOnlyList<DateTime>? GetDateTimeByBlocks(IEnumerable<int> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);

        var blockSet = blocks.ToHashSet();
        if (blockSet.Contains(0))
        {
            return null;
        }

        return GetLines<JournalTimeStampLine>()
            .Where(x => x.DateTime.HasValue && blockSet.Contains(x.Block))
            .Select(x => x.DateTime!.Value)
            .ToArray();
    }

    /// <summary>
    /// Gets the first <paramref name="number"/> parsed records.
    /// </summary>
    /// <param name="number">The number of records to return.</param>
    /// <returns>A snapshot containing up to <paramref name="number"/> records.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="number"/> is negative.</exception>
    public IReadOnlyList<JournalLine> GetFirstLines(int number)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(number);
        return Lines.Take(number).ToArray();
    }

    /// <summary>
    /// Gets the last <paramref name="number"/> parsed records.
    /// </summary>
    /// <param name="number">The number of records to return.</param>
    /// <returns>A snapshot containing up to <paramref name="number"/> records.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="number"/> is negative.</exception>
    public IReadOnlyList<JournalLine> GetLastLines(int number)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(number);
        return Lines.Skip(Math.Max(0, Lines.Count - number)).ToArray();
    }

    /// <summary>
    /// Gets the first record whose original physical line number matches <paramref name="number"/>.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <returns>The matching record, or <see langword="null"/> when no record has that number.</returns>
    public JournalLine? GetLineByNumber(int number) =>
        Lines.FirstOrDefault(line => line.Number == number);

    /// <summary>
    /// Gets all records of a specific journal-line subtype.
    /// </summary>
    /// <typeparam name="TLine">The requested journal-line subtype.</typeparam>
    /// <returns>A snapshot of matching records in encounter order.</returns>
    public IReadOnlyList<TLine> GetLines<TLine>() where TLine : JournalLine =>
        Lines.OfType<TLine>().ToArray();

    /// <summary>
    /// Gets records of a specific journal-line subtype filtered by a predicate.
    /// </summary>
    /// <typeparam name="TLine">The requested journal-line subtype.</typeparam>
    /// <param name="predicate">A filter predicate applied after type filtering.</param>
    /// <returns>A snapshot of matching records in encounter order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> is <see langword="null"/>.</exception>
    public IReadOnlyList<TLine> GetLines<TLine>(Func<TLine, bool> predicate) where TLine : JournalLine
    {
        ArgumentNullException.ThrowIfNull(predicate);

        return Lines.OfType<TLine>()
            .Where(predicate)
            .ToArray();
    }

    /// <summary>
    /// Gets all records in a specific block.
    /// </summary>
    /// <param name="block">The block number to query.</param>
    /// <returns>A snapshot of records whose <see cref="JournalLine.Block"/> equals <paramref name="block"/>.</returns>
    public IReadOnlyList<JournalLine> GetLinesByBlock(int block) =>
        Lines.Where(x => x.Block == block).ToArray();

    /// <summary>
    /// Gets all records in any of the specified blocks.
    /// </summary>
    /// <param name="blocks">The block numbers to query.</param>
    /// <returns>A snapshot of matching records in encounter order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="blocks"/> is <see langword="null"/>.</exception>
    public IReadOnlyList<JournalLine> GetLinesByBlocks(IEnumerable<int> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);

        var blockSet = blocks.ToHashSet();
        return Lines.Where(x => blockSet.Contains(x.Block)).ToArray();
    }

    /// <summary>
    /// Gets all records whose blocks have timestamps within the provided time window.
    /// </summary>
    /// <param name="fromDateTime">Lower bound timestamp (exclusive), or <see langword="null"/>.</param>
    /// <param name="toDateTime">Upper bound timestamp (exclusive), or <see langword="null"/>.</param>
    /// <returns>
    /// A snapshot of records in matching blocks. Returns an empty snapshot when both
    /// bounds are <see langword="null"/>.
    /// </returns>
    /// <remarks>
    /// Bounds are strict: records are matched only when timestamp &gt; from and timestamp &lt; to.
    /// </remarks>
    public IReadOnlyList<JournalLine> GetLinesByDateTime(DateTime? fromDateTime, DateTime? toDateTime)
    {
        if (!fromDateTime.HasValue && !toDateTime.HasValue)
        {
            return Array.Empty<JournalLine>();
        }

        var matchingBlocks = GetLines<JournalTimeStampLine>()
            .Where(x => x.DateTime.HasValue)
            .Where(x => !fromDateTime.HasValue || x.DateTime!.Value > fromDateTime.Value)
            .Where(x => !toDateTime.HasValue || x.DateTime!.Value < toDateTime.Value)
            .Select(x => x.Block)
            .ToHashSet();

        return GetLinesByBlocks(matchingBlocks);
    }

    /// <summary>
    /// Gets all records for a specific semantic line kind.
    /// </summary>
    /// <param name="kind">The line kind to match.</param>
    /// <returns>A snapshot of matching records in encounter order.</returns>
    public IReadOnlyList<JournalLine> GetLinesByKind(JournalLineKind kind) =>
        Lines.Where(line => line.Kind == kind).ToArray();

    /// <summary>
    /// Gets all records matching any of the specified runtime types.
    /// </summary>
    /// <param name="types">Concrete journal-line types to include.</param>
    /// <returns>A snapshot of matching records in encounter order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="types"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// At least one type is <see langword="null"/> or does not derive from <see cref="JournalLine"/>.
    /// </exception>
    public IReadOnlyList<JournalLine> GetLinesByTypes(params Type[] types)
    {
        ArgumentNullException.ThrowIfNull(types);

        if (types.Any(type => type is null || !typeof(JournalLine).IsAssignableFrom(type)))
        {
            throw new ArgumentException("Every type must derive from JournalLine.", nameof(types));
        }

        return Lines
            .Where(line => types.Any(type => type.IsInstanceOfType(line)))
            .ToArray();
    }

    /// <summary>
    /// Gets whether the journal contains API error messages.
    /// Equivalent to <see cref="ApiErrorCount"/> being greater than zero.
    /// </summary>
    public bool HasApiErrors => ApiErrorCount > 0;

    /// <summary>
    /// Gets whether any loaded third-party add-in assemblies were inferred from the journal.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public bool HasLoadedThirdPartyAssemblies => ThirdPartyLoadedAssemblyCount > 0;

    /// <summary>
    /// Gets whether any models were detected as loaded in the journal.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public bool HasLoadedModels => LoadedModelCount > 0;

    /// <summary>
    /// Gets whether recoverable parsing errors were reported.
    /// Equivalent to <see cref="ParsingErrorCount"/> being greater than zero.
    /// </summary>
    public bool HasParsingErrors => ParsingErrorCount > 0;

    /// <summary>
    /// Gets whether any recorded exceptions were identified in the journal.
    /// </summary>
    /// <remarks>
    /// This property uses <see cref="RecordedExceptionCount"/> and therefore triggers
    /// lazy exception analysis on first access.
    /// </remarks>
    public bool HasRecordedExceptions => RecordedExceptionCount > 0;

    /// <summary>
    /// Gets whether any record has an enum property set to <c>Unknown</c>.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public bool HasUnknownEnumValues => UnknownEnumValueCount > 0;

    /// <summary>
    /// Gets whether any worksharing sessions were reconstructed from the journal.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public bool HasWorksharingSessions => WorksharingSessionCount > 0;

    /// <summary>
    /// Gets the first available-GDI-objects count recorded in a GUI resource-usage record,
    /// computed on first access and cached. Null when no record reports it.
    /// </summary>
    public int? InitialGdiObjectsAvailable
    {
        get
        {
            if (!_initialGdiObjectsAvailableInitialized)
            {
                _initialGdiObjectsAvailable = Lines.OfType<JournalGuiResourceUsageLine>()
                    .Select(line => line.Available)
                    .FirstOrDefault(value => value.HasValue);

                _initialGdiObjectsAvailableInitialized = true;
            }

            return _initialGdiObjectsAvailable;
        }
    }

    /// <summary>
    /// Gets the first used-GDI-objects count recorded in a GUI resource-usage record,
    /// computed on first access and cached. Null when no record reports it.
    /// </summary>
    public int? InitialGdiObjectsUsed
    {
        get
        {
            if (!_initialGdiObjectsUsedInitialized)
            {
                _initialGdiObjectsUsed = Lines.OfType<JournalGuiResourceUsageLine>()
                    .Select(line => line.Used)
                    .FirstOrDefault(value => value.HasValue);

                _initialGdiObjectsUsedInitialized = true;
            }

            return _initialGdiObjectsUsed;
        }
    }

    /// <summary>
    /// Gets the first used-User-objects count recorded in a GUI resource-usage record,
    /// computed on first access and cached. Null when no record reports it.
    /// </summary>
    public int? InitialGdiObjectsUser
    {
        get
        {
            if (!_initialGdiObjectsUserInitialized)
            {
                _initialGdiObjectsUser = Lines.OfType<JournalGuiResourceUsageLine>()
                    .Select(line => line.User)
                    .FirstOrDefault(value => value.HasValue);

                _initialGdiObjectsUserInitialized = true;
            }

            return _initialGdiObjectsUser;
        }
    }

    /// <summary>
    /// Gets the available RAM from the initial memory-metrics line, when available.
    /// </summary>
    public int? InitialRamAvailable { get; }

    /// <summary>
    /// Gets the used RAM from the initial memory-metrics line, when available.
    /// </summary>
    public int? InitialRamUsed { get; }

    /// <summary>
    /// Gets the peak RAM from the initial memory-metrics line, when available.
    /// </summary>
    public int? InitialRamPeak { get; }

    /// <summary>
    /// Gets the available virtual memory from the initial memory-metrics line, when available.
    /// </summary>
    public int? InitialVmAvailable { get; }

    /// <summary>
    /// Gets the used virtual memory from the initial memory-metrics line, when available.
    /// </summary>
    public int? InitialVmUsed { get; }

    /// <summary>
    /// Gets the peak virtual memory from the initial memory-metrics line, when available.
    /// </summary>
    public int? InitialVmPeak { get; }

    /// <summary>
    /// Gets whether the journal records the start of journal playback.
    /// The result is computed on first access and then cached.
    /// </summary>
    public bool IsInPlaybackMode =>
        _isInPlaybackMode ??= Lines.OfType<JournalTimeStampLine>().Any(line =>
            line.Description?.StartsWith(
                "started journal file playback",
                StringComparison.Ordinal) == true);

    /// <summary>
    /// Gets the number of parsed logical records, not the physical file line count.
    /// </summary>
    public int LineCount => Lines.Count;

    /// <summary>
    /// Gets all parsed logical records in encounter order.
    /// </summary>
    /// <remarks>
    /// This is a read-only snapshot created at construction time.
    /// </remarks>
    public IReadOnlyList<JournalLine> Lines { get; }

    /// <summary>
    /// Gets the cached paired analysis of add-in assemblies and recorded exceptions.
    /// </summary>
    private LinkedAnalysisResult GetAssemblyExceptionAnalysis() =>
        _assemblyExceptionAnalysis ??= AddinAssemblyExceptionAnalyzer.Analyze(this);

    /// <summary>
    /// Gets the number of assemblies inferred from the journal that were not loaded
    /// (disabled add-ins or manifests with a load-failure message).
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public int DisabledAssemblyCount => AddinAssemblies.Count(assembly => !assembly.WasLoaded);

    /// <summary>
    /// Gets the number of inferred assemblies marked as loaded.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public int LoadedAssemblyCount => AddinAssemblies.Count(assembly => assembly.WasLoaded);

    /// <summary>
    /// Gets add-in assemblies inferred from the journal, with correlated
    /// recorded exceptions attached.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public IReadOnlyList<AddinAssembly> AddinAssemblies =>
        GetAssemblyExceptionAnalysis().Assemblies;

    /// <summary>
    /// Gets the number of loaded models detected in the journal.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public int LoadedModelCount => LoadedModels.Count;

    /// <summary>
    /// Gets loaded-model sequences inferred from commands/UI events.
    /// Currently only project documents (.rvt) are covered; .rfa family documents are not detected.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public IReadOnlyList<LoadedModel> LoadedModels =>
        _loadedModels ??= LoadedModelAnalyzer.GetLoadedModels(this);

    private GuiResourceTimeline GuiResourceTimeline =>
        _guiResourceTimeline ??= GuiResourceAnalyzer.GetTimeline(this);

    private MemoryMetricsTimeline MemoryMetricsTimeline =>
        _memoryMetricsTimeline ??= MemoryMetricsAnalyzer.GetTimeline(this);

    /// <summary>
    /// Gets the available-GDI-objects timeline; analysis runs on first access and is cached.
    /// </summary>
    public IReadOnlyList<JournalGuiResourcePoint> GdiAvailableTimeline => GuiResourceTimeline.GdiAvailable;

    /// <summary>
    /// Gets the used-GDI-objects timeline; analysis runs on first access and is cached.
    /// </summary>
    public IReadOnlyList<JournalGuiResourcePoint> GdiUsedTimeline => GuiResourceTimeline.GdiUsed;

    /// <summary>
    /// Gets the parsed machine name, when available.
    /// </summary>
    public string? Machine { get; }

    /// <summary>
    /// Gets the maximum number of GDI objects recorded as in use, computed on first access and cached.
    /// </summary>
    public int? MaxGdiObjectsUsed
    {
        get
        {
            if (!_maxGdiObjectsUsedInitialized)
            {
                _maxGdiObjectsUsed = Lines.OfType<JournalGuiResourceUsageLine>()
                    .Select(line => line.Used)
                    .Max();

                _maxGdiObjectsUsedInitialized = true;
            }

            return _maxGdiObjectsUsed;
        }
    }

    /// <summary>
    /// Gets the maximum number of User objects recorded as in use, computed on first access and cached.
    /// </summary>
    public int? MaxGdiObjectsUser
    {
        get
        {
            if (!_maxGdiObjectsUserInitialized)
            {
                _maxGdiObjectsUser = Lines.OfType<JournalGuiResourceUsageLine>()
                    .Select(line => line.User)
                    .Max();

                _maxGdiObjectsUserInitialized = true;
            }

            return _maxGdiObjectsUser;
        }
    }

    /// <summary>
    /// Gets the maximum recorded RAM peak, computed on first access and cached.
    /// </summary>
    public int? MaxRamPeak
    {
        get
        {
            if (!_maxRamPeakInitialized)
            {
                _maxRamPeak = Lines.OfType<JournalMemoryMetricsLine>()
                    .Select(line => line.RamPeak)
                    .Max();

                _maxRamPeakInitialized = true;
            }

            return _maxRamPeak;
        }
    }

    /// <summary>
    /// Gets the maximum recorded RAM usage, computed on first access and cached.
    /// </summary>
    public int? MaxRamUsed
    {
        get
        {
            if (!_maxRamUsedInitialized)
            {
                _maxRamUsed = Lines.OfType<JournalMemoryMetricsLine>()
                    .Select(line => line.RamUsed)
                    .Max();

                _maxRamUsedInitialized = true;
            }

            return _maxRamUsed;
        }
    }

    /// <summary>
    /// Gets the maximum recorded virtual-memory peak, computed on first access and cached.
    /// </summary>
    public int? MaxVmPeak
    {
        get
        {
            if (!_maxVmPeakInitialized)
            {
                _maxVmPeak = Lines.OfType<JournalMemoryMetricsLine>()
                    .Select(line => line.VmPeak)
                    .Max();

                _maxVmPeakInitialized = true;
            }

            return _maxVmPeak;
        }
    }

    /// <summary>
    /// Gets the maximum recorded virtual-memory usage, computed on first access and cached.
    /// </summary>
    public int? MaxVmUsed
    {
        get
        {
            if (!_maxVmUsedInitialized)
            {
                _maxVmUsed = Lines.OfType<JournalMemoryMetricsLine>()
                    .Select(line => line.VmUsed)
                    .Max();

                _maxVmUsedInitialized = true;
            }

            return _maxVmUsed;
        }
    }

    /// <summary>
    /// Gets the minimum number of GDI objects recorded as available, computed on first access and cached.
    /// </summary>
    public int? MinGdiObjectsAvailable
    {
        get
        {
            if (!_minGdiObjectsAvailableInitialized)
            {
                _minGdiObjectsAvailable = Lines.OfType<JournalGuiResourceUsageLine>()
                    .Select(line => line.Available)
                    .Min();

                _minGdiObjectsAvailableInitialized = true;
            }

            return _minGdiObjectsAvailable;
        }
    }

    /// <summary>
    /// Gets the minimum recorded available RAM, computed on first access and cached.
    /// </summary>
    public int? MinRamAvailable
    {
        get
        {
            if (!_minRamAvailableInitialized)
            {
                _minRamAvailable = Lines.OfType<JournalMemoryMetricsLine>()
                    .Select(line => line.RamAvailable)
                    .Min();

                _minRamAvailableInitialized = true;
            }

            return _minRamAvailable;
        }
    }

    /// <summary>
    /// Gets the minimum recorded available virtual memory, computed on first access and cached.
    /// </summary>
    public int? MinVmAvailable
    {
        get
        {
            if (!_minVmAvailableInitialized)
            {
                _minVmAvailable = Lines.OfType<JournalMemoryMetricsLine>()
                    .Select(line => line.VmAvailable)
                    .Min();

                _minVmAvailableInitialized = true;
            }

            return _minVmAvailable;
        }
    }

    /// <summary>
    /// Gets the parsed operating system version text, when available.
    /// </summary>
    public string? OsVersion { get; }

    /// <summary>
    /// Gets the number of recoverable parsing errors collected for this journal.
    /// </summary>
    public int ParsingErrorCount => ParsingErrors.Count;

    /// <summary>
    /// Gets recoverable parsing errors encountered while parsing this journal.
    /// </summary>
    /// <remarks>
    /// The collection is a read-only snapshot. Affected records remain in
    /// <see cref="Lines"/> and may contain successfully parsed fields.
    /// </remarks>
    public IReadOnlyList<JournalParsingError> ParsingErrors { get; }

    /// <summary>
    /// Gets the available-RAM timeline; analysis runs on first access and is cached.
    /// </summary>
    public IReadOnlyList<JournalMemoryMetricsPoint> RamAvailableTimeline => MemoryMetricsTimeline.RamAvailable;

    /// <summary>
    /// Gets the peak-RAM timeline; analysis runs on first access and is cached.
    /// </summary>
    public IReadOnlyList<JournalMemoryMetricsPoint> RamPeakTimeline => MemoryMetricsTimeline.RamPeak;

    /// <summary>
    /// Gets the used-RAM timeline; analysis runs on first access and is cached.
    /// </summary>
    public IReadOnlyList<JournalMemoryMetricsPoint> RamUsedTimeline => MemoryMetricsTimeline.RamUsed;

    /// <summary>
    /// Gets the journal path recorded inside the journal content, when available.
    /// </summary>
    public string? Path { get; }

    /// <summary>
    /// Gets total parse-processing time when assigned by the parser.
    /// </summary>
    public TimeSpan? ProcessingTime { get; internal set; }

    /// <summary>
    /// Gets the parsed release token, when available.
    /// </summary>
    public string? Release { get; }

    /// <summary>
    /// Gets the number of individual recorded exceptions in the journal.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public int RecordedExceptionCount => RecordedExceptions.Count;

    /// <summary>
    /// Gets the number of recorded exceptions explicitly marked as first-chance.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    /// <remarks>
    /// Only the Clarity add-in's <c>CLARITY: First Chance Exception: </c> marker is
    /// recognized; exceptions without that marker are not counted.
    /// </remarks>
    public int FirstChanceExceptionCount
    {
        get
        {
            if (!_firstChanceExceptionCountInitialized)
            {
                _firstChanceExceptionCount =
                    RecordedExceptions.Count(x => x.IsFirstChance == true);
                _firstChanceExceptionCountInitialized = true;
            }

            return _firstChanceExceptionCount;
        }
    }

    /// <summary>
    /// Gets recorded exceptions inferred from timestamp/API/comment lines, with
    /// correlated add-in assemblies attached.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public IReadOnlyList<RecordedException> RecordedExceptions =>
        GetAssemblyExceptionAnalysis().Exceptions;

    /// <summary>
    /// Gets the session duration computed from the first and last timestamp values.
    /// The value is computed on first access and then cached, including null.
    /// </summary>
    /// <remarks>
    /// Returns <see langword="null"/> when fewer than two timestamp values are available.
    /// </remarks>
    public TimeSpan? SessionTime
    {
        get
        {
            if (!_sessionTimeInitialized)
            {
                var timestamps = Lines
                    .OfType<JournalTimeStampLine>()
                    .Where(line => line.DateTime.HasValue)
                    .Select(line => line.DateTime.GetValueOrDefault())
                    .ToArray();

                _sessionTime = timestamps.Length < 2
                    ? null
                    : timestamps[^1] - timestamps[0];

                _sessionTimeInitialized = true;
            }

            return _sessionTime;
        }
    }

    /// <summary>
    /// Gets startup time based on known startup-command markers.
    /// The value is computed on first access and then cached, including null.
    /// </summary>
    /// <remarks>
    /// Command-ID probe order mirrors the original parser behavior:
    /// ID_REVIT_MODEL_BROWSER_OPEN, ID_STARTUP_PAGE, ID_FILE_MRU_FIRST, ID_REVIT_FILE_OPEN.
    /// </remarks>
    public TimeSpan? StartupTime
    {
        get
        {
            if (!_startupTimeInitialized)
            {
                var firstTimestamp = GetDateTimeByBlock(1);
                if (!firstTimestamp.HasValue)
                {
                    _startupTime = null;
                    _startupTimeInitialized = true;
                    return _startupTime;
                }

                string[] startupCommandIds =
                [
                    "ID_REVIT_MODEL_BROWSER_OPEN", // Revit 2019 and later
                    "ID_STARTUP_PAGE",             // Revit 2018 and earlier
                    "ID_FILE_MRU_FIRST",           // DynamoAutomation playback
                    "ID_REVIT_FILE_OPEN"           // Session started by opening a file directly
                ];

                foreach (var commandId in startupCommandIds)
                {
                    var command = Lines
                        .OfType<JournalCommandLine>()
                        .FirstOrDefault(line =>
                            string.Equals(line.CommandId, commandId, StringComparison.Ordinal));

                    if (command is null)
                    {
                        continue;
                    }

                    var timestamp = GetDateTimeByBlock(command.Block);
                    _startupTime = timestamp.HasValue
                        ? timestamp.Value - firstTimestamp.Value
                        : null;

                    _startupTimeInitialized = true;
                    return _startupTime;
                }

                _startupTime = null;
                _startupTimeInitialized = true;
            }

            return _startupTime;
        }
    }

    /// <summary>
    /// Returns a filtered text export of parsed records suitable for playback-focused scenarios.
    /// </summary>
    /// <param name="preserveTimeStamps">
    /// When <see langword="true"/>, timestamp lines are included; otherwise they are excluded.
    /// </param>
    /// <returns>
    /// A newline-joined string containing only:
    /// AddInEvent, Command, Data, Directive, KeyboardEvent, MiscCommand, MouseEvent, UiEvent,
    /// and optionally TimeStamp.
    /// </returns>
    /// <remarks>
    /// This output is not a byte-for-byte reconstruction of the original file.
    /// Line breaks are normalized to '\n'.
    /// </remarks>
    public string StripComments(bool preserveTimeStamps)
    {
        return string.Join(
            "\n",
            Lines
                .Where(line =>
                    line is JournalAddinEventLine
                        or JournalCommandLine
                        or JournalDataLine
                        or JournalDirectiveLine
                        or JournalKeyboardEventLine
                        or JournalMiscCommandLine
                        or JournalMouseEventLine
                        or JournalUiEventLine ||
                    (preserveTimeStamps && line is JournalTimeStampLine))
                .Select(line => line.RawText));
    }

    /// <summary>
    /// Gets the number of loaded assemblies whose vendor is not Autodesk (ADSK).
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public int ThirdPartyLoadedAssemblyCount =>
        AddinAssemblies.Count(assembly => assembly.ThirdParty && assembly.WasLoaded);

    /// <summary>
    /// Returns the name of the <see cref="Journal"/> type.
    /// </summary>
    public override string ToString() => nameof(Journal);

    /// <summary>
    /// Gets the number of records with an enum property set to <c>Unknown</c>.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public int UnknownEnumValueCount => UnknownEnumValueLines.Count;

    /// <summary>
    /// Gets records whose parsed enum property was set to <c>Unknown</c>, in
    /// physical line order. Analysis is performed on first access and then cached.
    /// </summary>
    public IReadOnlyList<JournalLine> UnknownEnumValueLines =>
        _unknownEnumValueLines ??= UnknownEnumValueAnalyzer.GetUnknownEnumValueLines(this);

    /// <summary>
    /// Gets the used-User-objects timeline; analysis runs on first access and is cached.
    /// </summary>
    public IReadOnlyList<JournalGuiResourcePoint> UserUsedTimeline => GuiResourceTimeline.UserUsed;

    /// <summary>
    /// Gets the parsed username, when available.
    /// </summary>
    public string? User { get; }

    /// <summary>
    /// Gets the parsed Revit version year, when available.
    /// </summary>
    public int? Version { get; }

    /// <summary>
    /// Gets the available-virtual-memory timeline; analysis runs on first access and is cached.
    /// </summary>
    public IReadOnlyList<JournalMemoryMetricsPoint> VmAvailableTimeline => MemoryMetricsTimeline.VmAvailable;

    /// <summary>
    /// Gets the peak-virtual-memory timeline; analysis runs on first access and is cached.
    /// </summary>
    public IReadOnlyList<JournalMemoryMetricsPoint> VmPeakTimeline => MemoryMetricsTimeline.VmPeak;

    /// <summary>
    /// Gets the used-virtual-memory timeline; analysis runs on first access and is cached.
    /// </summary>
    public IReadOnlyList<JournalMemoryMetricsPoint> VmUsedTimeline => MemoryMetricsTimeline.VmUsed;

    /// <summary>
    /// Gets whether playback interruption is recorded in the journal.
    /// The result is computed on first access and then cached.
    /// </summary>
    public bool WasPlaybackInterrupted =>
        _wasPlaybackInterrupted ??= Lines.OfType<JournalTimeStampLine>().Any(line =>
            line.Description is { } description &&
            description.StartsWith("stopped at line", StringComparison.Ordinal) &&
            description.EndsWith("journal file playback", StringComparison.Ordinal));

    /// <summary>
    /// Gets whether the journal indicates proper session termination.
    /// The result is computed on first access and then cached.
    /// </summary>
    public bool WasSessionTerminatedProperly =>
        _wasSessionTerminatedProperly ??= Lines.OfType<JournalTimeStampLine>().Any(line =>
            string.Equals(
                line.Description,
                "finished recording journal file",
                StringComparison.Ordinal));

    /// <summary>
    /// Gets the number of worksharing sessions reconstructed from the journal.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public int WorksharingSessionCount => WorksharingSessions.Count;

    /// <summary>
    /// Gets worksharing sessions reconstructed from journal SLOG entries.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public IReadOnlyList<WorksharingSession> WorksharingSessions =>
        _worksharingSessions ??= JournalWorksharingSessionAnalyzer.GetWorksharingSessions(this);

    /// <summary>
    /// Compares objects by reference so duplicate line instances can be detected reliably.
    /// </summary>
    private sealed class ReferenceEqualityComparer : IEqualityComparer<JournalLine>
    {
        /// <summary>
        /// Gets the shared comparer instance.
        /// </summary>
        public static ReferenceEqualityComparer Instance { get; } = new();

        /// <summary>
        /// Determines whether two records are the same object instance.
        /// </summary>
        /// <param name="x">The first record, which may be <see langword="null"/>.</param>
        /// <param name="y">The second record, which may be <see langword="null"/>.</param>
        /// <returns>
        /// <see langword="true"/> when both references point to the same instance;
        /// otherwise <see langword="false"/>.
        /// </returns>
        public bool Equals(JournalLine? x, JournalLine? y) => ReferenceEquals(x, y);

        /// <summary>
        /// Returns the identity hash code of a record.
        /// </summary>
        /// <param name="obj">The record whose identity hash code is returned.</param>
        /// <returns>A hash code based on object identity rather than record values.</returns>
        public int GetHashCode(JournalLine obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
    }
}