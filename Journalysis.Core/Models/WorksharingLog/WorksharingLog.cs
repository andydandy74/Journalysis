using System;
using System.Collections.Generic;
using System.Linq;
using Journalysis.Core.Analysis;

namespace Journalysis.Core.Models;

/// <summary>
/// Represents a parsed Revit worksharing log (<c>.slog</c> or rotated <c>.slog.bak</c> file).
/// </summary>
/// <remarks>
/// The constructor snapshots the provided session collection. Session order is preserved as parsed.
/// </remarks>
public sealed class WorksharingLog
{
    /// <summary>
    /// Initializes a parsed worksharing log.
    /// </summary>
    /// <param name="version">Worksharing log format version, when available.</param>
    /// <param name="sessions">Parsed sessions in encounter order.</param>
    /// <param name="parsingErrors">
    /// Recoverable parsing errors, or <see langword="null"/> when no errors were reported.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="sessions"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="sessions"/> or <paramref name="parsingErrors"/> contains null entries.
    /// </exception>
    public WorksharingLog(
        string? version,
        IReadOnlyList<WorksharingSession> sessions,
        IReadOnlyList<WorksharingLogParsingError>? parsingErrors = null)
    {
        ArgumentNullException.ThrowIfNull(sessions);

        // Take a snapshot so later external collection changes do not affect this log.
        var snapshot = sessions.ToArray();

        if (snapshot.Any(session => session is null))
        {
            throw new ArgumentException("Sessions cannot contain null entries.", nameof(sessions));
        }

        var parsingErrorSnapshot = parsingErrors?.ToArray() ?? Array.Empty<WorksharingLogParsingError>();

        if (parsingErrorSnapshot.Any(error => error is null))
        {
            throw new ArgumentException("Parsing errors cannot contain null entries.", nameof(parsingErrors));
        }

        Version = version;
        Sessions = Array.AsReadOnly(snapshot);
        ParsingErrors = Array.AsReadOnly(parsingErrorSnapshot);
    }

    private TimeSpan? _averageSessionDuration;
    private bool _averageSessionDurationInitialized;
    private IReadOnlyList<string>? _differingBuilds;
    private DateTime? _firstSessionStart;
    private bool _firstSessionStartInitialized;
    private bool? _hasDifferingBuilds;
    private bool? _hasParsingErrors;
    private bool? _hasSyncEventOverlaps;
    private bool? _hasUnterminatedSessions;
    private DateTime? _lastSessionEnd;
    private bool _lastSessionEndInitialized;
    private TimeSpan? _logTimespan;
    private bool _logTimespanInitialized;
    private int? _outlierBuildSessionCount;
    private string? _predominantRevitBuild;
    private bool _predominantRevitBuildInitialized;
    private int? _revitVersion;
    private bool _revitVersionInitialized;
    private IReadOnlyList<SyncEventOverlap>? _syncEventOverlaps;

    /// <summary>
    /// Gets whether at least one session was recorded with a different Revit build.
    /// The result is computed on first access and then cached.
    /// </summary>
    /// <remarks>
    /// Returns <see langword="false"/> when the log contains no sessions or when all
    /// sessions share one build. A missing build counts as a distinct value.
    /// </remarks>
    public bool HasDifferingBuilds =>
        _hasDifferingBuilds ??= Sessions
            .Select(x => x.RevitBuild)
            .Distinct(StringComparer.Ordinal)
            .Count() > 1;

    /// <summary>
    /// Gets whether at least one session has no recorded end timestamp.
    /// The result is computed on first access and then cached.
    /// </summary>
    /// <remarks>
    /// Returns <see langword="false"/> when the log contains no sessions.
    /// </remarks>
    public bool HasUnterminatedSessions =>
        _hasUnterminatedSessions ??= Sessions.Any(x => !x.WasTerminatedProperly);

    /// <summary>
    /// Gets the average duration of sessions that have both a start and an end timestamp.
    /// Null when no session has a recorded duration. Computed on first access and cached.
    /// </summary>
    public TimeSpan? AverageSessionDuration
    {
        get
        {
            if (!_averageSessionDurationInitialized)
            {
                var durations = Sessions.Select(x => x.Duration).OfType<TimeSpan>().ToArray();
                _averageSessionDuration = durations.Length == 0
                    ? null
                    : TimeSpan.FromTicks((long)durations.Average(x => x.Ticks));
                _averageSessionDurationInitialized = true;
            }

            return _averageSessionDuration;
        }
    }

    /// <summary>
    /// Gets the unique Revit builds that are not the predominant build.
    /// Missing builds are excluded. Computed on first access and cached.
    /// </summary>
    public IReadOnlyList<string> DifferingBuilds =>
        _differingBuilds ??= (IReadOnlyList<string>)Sessions
            .Select(x => x.RevitBuild)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .Where(x => !string.Equals(x, PredominantRevitBuild, StringComparison.Ordinal))
            .ToArray();

    /// <summary>
    /// Gets the time between the first and last recorded event in the log.
    /// Null when the log contains no events. Computed on first access and cached.
    /// </summary>
    public TimeSpan? LogTimespan
    {
        get
        {
            if (!_logTimespanInitialized)
            {
                var times = Sessions.SelectMany(x => x.Events).Select(x => x.DateTime).ToArray();
                _logTimespan = times.Length == 0 ? null : times.Max() - times.Min();
                _logTimespanInitialized = true;
            }

            return _logTimespan;
        }
    }

    /// <summary>
    /// Gets the most frequent Revit build across sessions, with the build from the
    /// most recent session winning ties. Null when no build was recorded.
    /// Computed on first access and cached.
    /// </summary>
    public string? PredominantRevitBuild
    {
        get
        {
            if (!_predominantRevitBuildInitialized)
            {
                var groups = Sessions.Reverse()
                    .Select(x => x.RevitBuild)
                    .OfType<string>()
                    .GroupBy(x => x, StringComparer.Ordinal)
                    .OrderByDescending(x => x.Count())
                    .ToArray();
                _predominantRevitBuild = groups.Length == 0 ? null : groups[0].Key;
                _predominantRevitBuildInitialized = true;
            }

            return _predominantRevitBuild;
        }
    }

    /// <summary>
    /// Gets the most frequent Revit major version across sessions, with the version
    /// from the most recent session winning ties. Null when no version was recorded.
    /// Computed on first access and cached.
    /// </summary>
    public int? RevitVersion
    {
        get
        {
            if (!_revitVersionInitialized)
            {
                var groups = Sessions.Reverse()
                    .Select(x => x.RevitVersion)
                    .OfType<int>()
                    .GroupBy(x => x)
                    .OrderByDescending(x => x.Count())
                    .ToArray();
                _revitVersion = groups.Length == 0 ? null : groups[0].Key;
                _revitVersionInitialized = true;
            }

            return _revitVersion;
        }
    }

    /// <summary>
    /// Gets the first session with the specified identifier.
    /// </summary>
    /// <param name="id">Session identifier, for example <c>$1a2b3c4d</c>.</param>
    /// <returns>The matching session, or <see langword="null"/> when none is found.</returns>
    public WorksharingSession? GetSessionById(string id) =>
        Sessions.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.Ordinal));

    /// <summary>
    /// Gets whether any recoverable parsing errors were reported.
    /// The result is computed on first access and then cached.
    /// </summary>
    public bool HasParsingErrors =>
        _hasParsingErrors ??= ParsingErrors.Count > 0;

    /// <summary>
    /// Gets the file type the log was parsed from.
    /// </summary>
    /// <remarks>
    /// <see cref="WorksharingLogFileType.Unknown"/> for inline text or a path without
    /// a recognized worksharing log extension. Assigned by the parser.
    /// </remarks>
    public WorksharingLogFileType FileType { get; internal set; }

    /// <summary>
    /// Gets the earliest session start timestamp, when available.
    /// The result is computed on first access and then cached.
    /// </summary>
    public DateTime? FirstSessionStart
    {
        get
        {
            if (!_firstSessionStartInitialized)
            {
                var starts = Sessions.Select(x => x.Start).Where(x => x.HasValue).Select(x => x.Value).ToArray();
                _firstSessionStart = starts.Length == 0 ? null : starts.Min();
                _firstSessionStartInitialized = true;
            }

            return _firstSessionStart;
        }
    }

    /// <summary>
    /// Gets whether at least one overlapping synchronize-with-central pair was found.
    /// The result is computed on first access and then cached.
    /// </summary>
    public bool HasSyncEventOverlaps =>
        _hasSyncEventOverlaps ??= SyncEventOverlaps.Count > 0;

    /// <summary>
    /// Gets the latest session end timestamp, when available.
    /// The result is computed on first access and then cached.
    /// </summary>
    public DateTime? LastSessionEnd
    {
        get
        {
            if (!_lastSessionEndInitialized)
            {
                var ends = Sessions.Select(x => x.End).Where(x => x.HasValue).Select(x => x.Value).ToArray();
                _lastSessionEnd = ends.Length == 0 ? null : ends.Max();
                _lastSessionEndInitialized = true;
            }

            return _lastSessionEnd;
        }
    }

    /// <summary>
    /// Gets the number of physical lines read from the log, including the header,
    /// metadata lines, and lines that could not be parsed. Assigned by the parser.
    /// </summary>
    public int LineCount { get; internal set; }

    /// <summary>
    /// Gets the number of recoverable parsing errors reported for this log.
    /// </summary>
    public int ParsingErrorCount => ParsingErrors.Count;

    /// <summary>
    /// Gets recoverable parsing errors in encounter order.
    /// </summary>
    public IReadOnlyList<WorksharingLogParsingError> ParsingErrors { get; }

    /// <summary>
    /// Gets the time spent parsing the log file, when measured.
    /// </summary>
    public TimeSpan? ProcessingTime { get; internal set; }

    /// <summary>
    /// Gets the number of sessions in this log.
    /// </summary>
    public int SessionCount => Sessions.Count;

    /// <summary>
    /// Gets the parsed sessions in encounter order.
    /// </summary>
    public IReadOnlyList<WorksharingSession> Sessions { get; }

    /// <summary>
    /// Gets overlapping synchronize-with-central pairs across all sessions.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    /// <remarks>
    /// Touching endpoints count as overlaps. Operations without end markers
    /// are excluded. Results are individual pairs, not merged groups.
    /// </remarks>
    public IReadOnlyList<SyncEventOverlap> SyncEventOverlaps =>
        _syncEventOverlaps ??= SyncEventOverlapAnalyzer.GetSyncEventOverlaps(this);

    /// <summary>
    /// Gets the number of overlapping synchronize-with-central pairs across all sessions.
    /// Analysis is performed on first access and then cached.
    /// </summary>
    public int SyncEventOverlapCount => SyncEventOverlaps.Count;

    /// <summary>
    /// Gets the number of sessions with no recorded end timestamp.
    /// </summary>
    public int UnterminatedSessionCount => Sessions.Count(x => !x.WasTerminatedProperly);

    /// <summary>
    /// Gets the number of sessions whose Revit build differs from the predominant build.
    /// The result is computed on first access and then cached.
    /// </summary>
    /// <remarks>
    /// A session is an outlier when its build differs from <see cref="PredominantRevitBuild"/>;
    /// a missing build therefore counts as an outlier. When several builds tie for the
    /// highest frequency, the one from the most recent session is the baseline.
    /// </remarks>
    public int OutlierBuildSessionCount
    {
        get
        {
            if (_outlierBuildSessionCount is null)
            {
                var predominant = PredominantRevitBuild;
                _outlierBuildSessionCount = Sessions.Count(
                    x => !string.Equals(x.RevitBuild, predominant, StringComparison.Ordinal));
            }

            return _outlierBuildSessionCount.Value;
        }
    }

    /// <summary>
    /// Returns the name of the <see cref="WorksharingLog"/> type.
    /// </summary>
    public override string ToString() => nameof(WorksharingLog);

    /// <summary>
    /// Gets the worksharing log format version, when available.
    /// </summary>
    public string? Version { get; }
}
