using System;
using System.Collections.Generic;
using System.Linq;
using Journalysis.Core.Models;

namespace Journalysis.Core.Parsing;

/// <summary>
/// Parser pass 1: assembles physical lines into logical journal records and
/// classifies each record into a concrete <see cref="JournalLine"/> subtype.
/// </summary>
/// <remarks>
/// This pass performs structural grouping only. Type-specific field extraction
/// is deferred to parser pass 2.
/// </remarks>
internal static class JournalRecordBuilder
{
    /// <summary>
    /// Builds logical records from normalized physical lines.
    /// </summary>
    /// <param name="physicalLines">Raw physical lines in source order.</param>
    /// <returns>
    /// A result containing pass-1 records and final block count.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="physicalLines"/> is <see langword="null"/>.</exception>
    internal static JournalRecordBuilderResult Build(IEnumerable<string> physicalLines)
    {
        ArgumentNullException.ThrowIfNull(physicalLines);

        var records = new List<JournalLine>();
        var state = new JournalRecordBuilderState();

        foreach (var rawPhysicalLine in physicalLines)
        {
            state.PhysicalLineNumber++;

            var line = NormalizeLine(rawPhysicalLine);

            // Ignore empty/very short lines.
            if (line.Length < 2)
            {
                continue;
            }

            // The logic relies on these ordered checks:
            // 1) classify known new records
            // 2) append multiline continuations
            // 3) special handling for apostrophe lines / system information
            // 4) fallback to misc command
            if (TryCreateNewRecord(line, state, records))
            {
                if (records[^1] is not JournalTimeStampLine)
                {
                    state.CurrentStartupInformationType = JournalSystemInformationType.Unknown;
                }

                continue;
            }

            if (TryAppendContinuation(line, records))
            {
                state.CurrentStartupInformationType = JournalSystemInformationType.Unknown;
                continue;
            }

            if (line[0] == '\'')
            {
                HandleApostropheLine(line, state, records);
            }
            else
            {
                records.Add(new JournalMiscCommandLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            }
        }

        return new JournalRecordBuilderResult(records, state.CurrentBlock);
    }

    /// <summary>
    /// Handles apostrophe-prefixed lines that may be comments, continuations,
    /// or system-information records.
    /// </summary>
    /// <param name="line">Normalized input line.</param>
    /// <param name="state">Mutable builder state.</param>
    /// <param name="records">Accumulated logical records.</param>
    private static void HandleApostropheLine(
        string line,
        JournalRecordBuilderState state,
        List<JournalLine> records)
    {
        if (records.Count == 0)
        {
            records.Add(new JournalCommentLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return;
        }

        var previous = records[^1];

        // Append linebreaks in API messages. Continuations can start with either
        // 'text or ' text; the latter still belongs to the open message.
        if (previous is JournalApiMessageLine &&
            !previous.RawText.EndsWith("}", StringComparison.Ordinal) &&
            line.Length > 2 &&
            !line.Contains(":<", StringComparison.Ordinal))
        {
            var continuationStart = line[1] == ' ' ? 2 : 1;
            var separator = previous.RawText.EndsWith(" ", StringComparison.Ordinal)
                ? string.Empty
                : " ";
            previous.RawText += separator + line[continuationStart..];
            return;
        }

        if (line.Length > 1 &&
            line[1] != ' ' &&
            previous is JournalTimeStampLine)
        {
            previous.RawText += " " + line[1..];
            return;
        }

        if (line.Length > 1 &&
            line[1] != ' ' &&
            previous is JournalTaskDialogLine)
        {
            previous.RawText += " " + line[1..];
            return;
        }

        if (previous is JournalAntecedentLine)
        {
            // Breadcrumbs of an ANTECEDENT block start directly with an apostrophe
            // (for example 'onCommand ...). Keep them with their header so the whole
            // block stays one logical record.
            previous.RawText += "\n" + line[1..];
            return;
        }

        // An unclosed graphics block must not swallow the following OS section.
        if (state.RevitGraphicsInformationStarted &&
            line.Contains(":< OPERATING SYSTEM INFORMATION:", StringComparison.Ordinal))
        {
            state.RevitGraphicsInformationStarted = false;
            state.RevitGraphicsInformationProcessed = true;
        }

        if (state.RevitGraphicsInformationStarted)
        {
            if (line.Contains(":< Revit Graphics Information", StringComparison.Ordinal))
            {
                state.RevitGraphicsInformationStarted = false;
                state.RevitGraphicsInformationProcessed = true;
                records.Add(new JournalCommentLine(state.PhysicalLineNumber, line, state.CurrentBlock));
                return;
            }

            if (HasGraphicsInformationPayload(line))
            {
                records.Add(new JournalSystemInformationLine(
                    state.PhysicalLineNumber,
                    line,
                    state.CurrentBlock,
                    JournalSystemInformationType.RevitGraphicsInformation));
                return;
            }

            records.Add(new JournalCommentLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return;
        }

        if (!state.RevitGraphicsInformationProcessed &&
            line.Contains(":< Revit Graphics Information", StringComparison.Ordinal))
        {
            state.RevitGraphicsInformationStarted = true;
            records.Add(new JournalCommentLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return;
        }

        if (state.LogSummaryStarted)
        {
            if (IsLogSummaryGroupHeader(line))
            {
                records.Add(new JournalLogSummaryLine(
                    state.PhysicalLineNumber,
                    line,
                    state.CurrentBlock,
                    JournalLogSummaryEntryType.GroupHeader,
                    state.CurrentLogSummaryPosition));
                return;
            }

            if (IsLogSummaryEntry(line))
            {
                records.Add(new JournalLogSummaryLine(
                    state.PhysicalLineNumber,
                    line,
                    state.CurrentBlock,
                    JournalLogSummaryEntryType.Entry,
                    state.CurrentLogSummaryPosition));
                return;
            }

            state.LogSummaryStarted = false;
        }

        if (!state.SystemInformationStarted)
        {
            if (line.Contains(":< SystemSettings:", StringComparison.Ordinal))
            {
                state.CurrentStartupInformationType = JournalSystemInformationType.SystemSettings;
                records.Add(new JournalCommentLine(state.PhysicalLineNumber, line, state.CurrentBlock));
                return;
            }

            if (state.CurrentStartupInformationType == JournalSystemInformationType.SystemSettings &&
                HasSystemSettingsPayload(line))
            {
                records.Add(new JournalSystemInformationLine(
                    state.PhysicalLineNumber,
                    line,
                    state.CurrentBlock,
                    JournalSystemInformationType.SystemSettings));
                return;
            }

            if (state.CurrentStartupInformationType == JournalSystemInformationType.RevitLicense &&
                HasLicensePayload(line))
            {
                records.Add(new JournalSystemInformationLine(
                    state.PhysicalLineNumber,
                    line,
                    state.CurrentBlock,
                    JournalSystemInformationType.RevitLicense));
                return;
            }

            state.CurrentStartupInformationType = JournalSystemInformationType.Unknown;
        }

        if (line.StartsWith("' ", StringComparison.Ordinal) &&
            previous is JournalCommentLine &&
            !line.Contains(":<", StringComparison.Ordinal))
        {
            previous.RawText += " " + line[2..].TrimStart();
            return;
        }

        if (state.SystemInformationStarted)
        {
            if (line.Contains(":< PROCESSOR INFORMATION:", StringComparison.Ordinal))
            {
                state.CurrentSystemInformationType = JournalSystemInformationType.Processor;
                records.Add(new JournalCommentLine(state.PhysicalLineNumber, line, state.CurrentBlock));
                return;
            }

            if (line.Contains(":< VIDEO CONTROLLER INFORMATION:", StringComparison.Ordinal))
            {
                state.CurrentSystemInformationType = JournalSystemInformationType.VideoController;
                records.Add(new JournalCommentLine(state.PhysicalLineNumber, line, state.CurrentBlock));
                return;
            }

            if (line.Contains(":< PRINTER INFORMATION:", StringComparison.Ordinal))
            {
                state.CurrentSystemInformationType = JournalSystemInformationType.Printer;
                records.Add(new JournalCommentLine(state.PhysicalLineNumber, line, state.CurrentBlock));
                return;
            }

            if (line.Contains(":< PRINTER CONFIGURATION INFORMATION:", StringComparison.Ordinal))
            {
                state.CurrentSystemInformationType = JournalSystemInformationType.PrinterConfiguration;
                records.Add(new JournalCommentLine(state.PhysicalLineNumber, line, state.CurrentBlock));
                return;
            }

            if (line.Contains(" INFORMATION:", StringComparison.Ordinal))
            {
                state.CurrentSystemInformationType = JournalSystemInformationType.Unknown;
                records.Add(new JournalCommentLine(state.PhysicalLineNumber, line, state.CurrentBlock));
                return;
            }

            if (line.Contains(":<    ", StringComparison.Ordinal))
            {
                var afterMarker = line[(line.IndexOf(":<    ", StringComparison.Ordinal) + 6)..];

                if (afterMarker.StartsWith(" ", StringComparison.Ordinal) ||
                    !afterMarker.Contains(" : ", StringComparison.Ordinal))
                {
                    records.Add(new JournalCommentLine(state.PhysicalLineNumber, line, state.CurrentBlock));
                }
                else
                {
                    records.Add(new JournalSystemInformationLine(
                        state.PhysicalLineNumber,
                        line,
                        state.CurrentBlock,
                        state.CurrentSystemInformationType));
                }

                return;
            }

            records.Add(new JournalCommentLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return;
        }

        if (line.Contains(":< OPERATING SYSTEM INFORMATION:", StringComparison.Ordinal))
        {
            state.SystemInformationStarted = true;
            state.CurrentSystemInformationType = JournalSystemInformationType.OperatingSystem;
        }

        records.Add(new JournalCommentLine(state.PhysicalLineNumber, line, state.CurrentBlock));
    }

    /// <summary>
    /// Strips the leading apostrophe and journal counter prefix from a
    /// Revit Graphics Information record.
    /// </summary>
    /// <param name="rawText">Raw record text.</param>
    /// <returns>Trimmed key/value payload.</returns>
    internal static string GetGraphicsInformationPayload(string rawText)
    {
        var text = rawText.Length > 0 && rawText[0] == '\''
            ? rawText[1..]
            : rawText;

        var markerIndex = text.IndexOf(":<", StringComparison.Ordinal);

        if (markerIndex > 0 &&
            text[..markerIndex].All(c => char.IsWhiteSpace(c) || char.IsDigit(c)))
        {
            text = text[(markerIndex + 2)..];
        }

        return text.Trim();
    }

    /// <summary>
    /// Determines whether a comment-like line carries a graphics-information key/value payload.
    /// </summary>
    /// <param name="line">Normalized input line.</param>
    private static bool HasGraphicsInformationPayload(string line)
    {
        var payload = GetGraphicsInformationPayload(line);
        var separatorIndex = payload.IndexOf(':');

        return separatorIndex > 0 &&
               payload[..separatorIndex].Any(char.IsLetter) &&
               (separatorIndex + 1 >= payload.Length || payload[separatorIndex + 1] != '<');
    }

    /// <summary>
    /// Extracts the payload following the <c>:&lt;</c> marker from a comment line.
    /// </summary>
    /// <param name="rawText">Raw or normalized record text.</param>
    /// <returns>Trimmed payload, or <see langword="null"/> when no marker is present.</returns>
    internal static string? GetCommentPayload(string rawText)
    {
        var text = rawText.Length > 0 && rawText[0] == '\''
            ? rawText[1..]
            : rawText;

        var markerIndex = text.IndexOf(":< ", StringComparison.Ordinal);

        if (markerIndex <= 0 ||
            !text[..markerIndex].All(c => char.IsWhiteSpace(c) || char.IsDigit(c)))
        {
            return null;
        }

        var payload = text[(markerIndex + 3)..].Trim();
        return payload.Length == 0 ? null : payload;
    }

    /// <summary>
    /// License keys observed after "Delayed start".
    /// </summary>
    private static readonly HashSet<string> LicenseKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "License mode", "Status", "Type", "Usage", "Behavior", "Expiration"
    };

    /// <summary>
    /// Determines whether a startup comment line carries an inverted value=key SystemSettings entry.
    /// </summary>
    /// <param name="line">Normalized input line.</param>
    private static bool HasSystemSettingsPayload(string line)
    {
        var payload = GetCommentPayload(line);
        if (payload is null)
        {
            return false;
        }

        var separatorIndex = payload.IndexOf('=');
        if (separatorIndex <= 0 || separatorIndex == payload.Length - 1)
        {
            return false;
        }

        var key = payload[(separatorIndex + 1)..].Trim();
        return key.Length > 0 && key.All(c => char.IsLetterOrDigit(c) || c == '_');
    }

    /// <summary>
    /// Determines whether a startup comment line carries a known License key/value entry.
    /// </summary>
    /// <param name="line">Normalized input line.</param>
    private static bool HasLicensePayload(string line)
    {
        var payload = GetCommentPayload(line);
        if (payload is null)
        {
            return false;
        }

        var separatorIndex = payload.IndexOf(": ", StringComparison.Ordinal);
        return separatorIndex > 0 && LicenseKeys.Contains(payload[..separatorIndex].Trim());
    }

    /// <summary>
    /// Determines whether a comment line is a Log Summary group header (".Group").
    /// </summary>
    /// <param name="line">Normalized input line.</param>
    private static bool IsLogSummaryGroupHeader(string line)
    {
        var payload = GetCommentPayload(line);
        return payload is not null &&
               payload.Length > 1 &&
               payload[0] == '.' &&
               payload[1] != '.' &&
               !payload.Contains('=');
    }

    /// <summary>
    /// Determines whether a comment line is a Log Summary entry ("...Key = Value").
    /// </summary>
    /// <param name="line">Normalized input line.</param>
    private static bool IsLogSummaryEntry(string line)
    {
        var payload = GetCommentPayload(line);
        return payload is not null &&
               payload.StartsWith("...", StringComparison.Ordinal) &&
               payload.Length > 3 &&
               payload[3] != '.' &&
               payload.Contains(" = ");
    }

    /// <summary>
    /// Determines whether a line starts a timestamp record.
    /// </summary>
    /// <param name="line">Normalized input line.</param>
    private static bool IsTimeStampStart(string line) =>
        line.StartsWith("'C ", StringComparison.Ordinal) ||
        line.StartsWith("'H ", StringComparison.Ordinal) ||
        line.StartsWith("'E ", StringComparison.Ordinal) ||
        line.StartsWith("' C ", StringComparison.Ordinal) ||
        line.StartsWith("' H ", StringComparison.Ordinal) ||
        line.StartsWith("' E ", StringComparison.Ordinal);

    /// <summary>
    /// Mouse-event prefixes generated from <see cref="JournalMouseEventType"/> values.
    /// </summary>
    private static readonly string[] MousePrefixes =
        Enum.GetValues<JournalMouseEventType>()
            .Where(type => type != JournalMouseEventType.Unknown)
            .Select(type => $"Jrn.{type}")
            .ToArray();

    /// <summary>
    /// Maps add-in data comment markers to their record subtypes.
    /// </summary>
    private static readonly (string Marker, JournalAddinDataType Type)[] AddinDataMarkers =
    [
        ("[Jrn.DisabledUserAddIn]", JournalAddinDataType.DisabledAddin),
        ("[Jrn.AddInManifest]", JournalAddinDataType.LoadedAddin),
        ("[Jrn.AddInDynamicUpdate]", JournalAddinDataType.ThirdPartyUpdater)
    ];

    /// <summary>
    /// Attempts to classify an add-in data comment marker.
    /// </summary>
    /// <param name="line">Normalized input line.</param>
    /// <param name="type">Classified add-in data type when found.</param>
    private static bool TryGetAddinDataType(string line, out JournalAddinDataType type)
    {
        foreach (var (marker, candidate) in AddinDataMarkers)
        {
            if (line.StartsWith("' " + marker, StringComparison.Ordinal))
            {
                type = candidate;
                return true;
            }
        }

        type = JournalAddinDataType.Unknown;
        return false;
    }

    /// <summary>
    /// Applies first-pass line normalization.
    /// </summary>
    /// <param name="line">Input physical line.</param>
    /// <returns>Normalized line text.</returns>
    /// <remarks>
    /// Matches original parser behavior:
    /// trim leading spaces, then remove trailing newline and null characters.
    /// </remarks>
    private static string NormalizeLine(string? line)
    {
        // Trim leading spaces and remove trailing newline and null characters.
        return (line ?? string.Empty)
            .TrimStart()
            .TrimEnd('\n')
            .TrimEnd('\0');
    }

    /// <summary>
    /// Determines whether a line starts with any configured prefix.
    /// </summary>
    /// <param name="line">Input line.</param>
    /// <param name="prefixes">Candidate prefixes.</param>
    private static bool StartsWithAny(string line, string[] prefixes)
    {
        foreach (var prefix in prefixes)
        {
            if (line.StartsWith(prefix, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Attempts to append a physical line as continuation text to the previous record.
    /// </summary>
    /// <param name="line">Normalized input line.</param>
    /// <param name="records">Accumulated logical records.</param>
    /// <returns><see langword="true"/> when continuation was applied; otherwise <see langword="false"/>.</returns>
    private static bool TryAppendContinuation(string line, List<JournalLine> records)
    {
        if (records.Count == 0)
        {
            return false;
        }

        // Timestamp lines must be handled as new records
        // by TryCreateNewRecord and never consumed as continuation text.
        if (IsTimeStampStart(line))
        {
            return false;
        }

        var previous = records[^1];

        // Append linebreaks to previous line if previous raw text ends with "_".
        if (previous.RawText.Length > 0 && previous.RawText[^1] == '_')
        {
            previous.RawText = previous.RawText[..^1] + line;
            return true;
        }

        // Append linebreaks in commands.
        if (line[0] == ',')
        {
            previous.RawText = (previous.RawText + line).Replace(" _,", ",", StringComparison.Ordinal);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Attempts to classify a line as a new logical record.
    /// </summary>
    /// <param name="line">Normalized input line.</param>
    /// <param name="state">Mutable builder state.</param>
    /// <param name="records">Accumulated logical records.</param>
    /// <returns><see langword="true"/> when a new record was created; otherwise <see langword="false"/>.</returns>
    private static bool TryCreateNewRecord(
        string line,
        JournalRecordBuilderState state,
        List<JournalLine> records)
    {
        if (IsTimeStampStart(line))
        {
            state.CurrentBlock++;
            var isLogSummaryHeader = line.Contains(":< Log Summary", StringComparison.Ordinal);
            state.LogSummaryStarted = isLogSummaryHeader;
            if (isLogSummaryHeader)
            {
                state.LogSummaryCount++;
                state.CurrentLogSummaryPosition =
                    state.LastTimeStampWasJournalExit ? LogSummaryPosition.Shutdown
                        : state.LogSummaryCount == 1 ? LogSummaryPosition.Startup
                        : LogSummaryPosition.Body;
            }
            state.LastTimeStampWasJournalExit = line.Contains(";  Journal Exit", StringComparison.Ordinal);
            state.CurrentStartupInformationType =
                !state.SystemInformationStarted &&
                line.Contains(":< Delayed start", StringComparison.Ordinal)
                    ? JournalSystemInformationType.RevitLicense
                    : JournalSystemInformationType.Unknown;
            records.Add(new JournalTimeStampLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return true;
        }

        if (line.Contains(":< API_SUCCESS { ", StringComparison.Ordinal))
        {
            records.Add(new JournalApiMessageLine(state.PhysicalLineNumber, line, state.CurrentBlock, isError: false));
            return true;
        }

        if (line.Contains(":< API_ERROR { ", StringComparison.Ordinal))
        {
            records.Add(new JournalApiMessageLine(state.PhysicalLineNumber, line, state.CurrentBlock, isError: true));
            return true;
        }

        if (line.Contains("!BIG_GAP", StringComparison.Ordinal))
        {
            records.Add(new JournalBigGapLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return true;
        }

        if (line.Contains(":: Delta VM: ", StringComparison.Ordinal) ||
            line.StartsWith("' 0:< Initial VM: ", StringComparison.Ordinal))
        {
            records.Add(new JournalMemoryMetricsLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return true;
        }

        if (line.Contains(":< GUI Resource Usage GDI: ", StringComparison.Ordinal))
        {
            records.Add(new JournalGuiResourceUsageLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return true;
        }

        if (line.StartsWith("' [Jrn.BasicFileInfo]", StringComparison.Ordinal))
        {
            records.Add(new JournalBasicFileInfoLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return true;
        }

        if (line.StartsWith("' [Jrn.ExternalEventExecution]", StringComparison.Ordinal))
        {
            records.Add(new JournalExternalEventLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return true;
        }

        if (TryGetAddinDataType(line, out var addinDataType))
        {
            records.Add(new JournalAddinDataLine(
                state.PhysicalLineNumber,
                line,
                state.CurrentBlock,
                addinDataType));
            return true;
        }

        if (line.Contains(":< TaskDialog \"", StringComparison.Ordinal))
        {
            records.Add(new JournalTaskDialogLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return true;
        }

        if (line.Contains(":< ANTECEDENT:", StringComparison.Ordinal))
        {
            records.Add(new JournalAntecedentLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return true;
        }

        if (line.StartsWith("Jrn.Data ", StringComparison.Ordinal))
        {
            records.Add(new JournalDataLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return true;
        }

        if (line.StartsWith("Jrn.Directive ", StringComparison.Ordinal))
        {
            records.Add(new JournalDirectiveLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return true;
        }

        if (line.StartsWith("Jrn.Command ", StringComparison.Ordinal))
        {
            records.Add(new JournalCommandLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            if (state.CommandCount < 2)
            {
                state.CommandCount++;
            }

            return true;
        }

        if (line.StartsWith("Jrn.Key ", StringComparison.Ordinal))
        {
            records.Add(new JournalKeyboardEventLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return true;
        }

        if (line.StartsWith("Jrn.AddInEvent ", StringComparison.Ordinal))
        {
            records.Add(new JournalAddinEventLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return true;
        }

        if (StartsWithAny(line, MousePrefixes))
        {
            records.Add(new JournalMouseEventLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return true;
        }

        if (StartsWithAny(line, UiPrefixes))
        {
            records.Add(new JournalUiEventLine(state.PhysicalLineNumber, line, state.CurrentBlock));
            return true;
        }

        if (line.Contains(":< SLOG ", StringComparison.Ordinal))
        {
            var entryType = line.Contains(":< SLOG $", StringComparison.Ordinal)
                ? JournalWorksharingEntryType.Event
                : JournalWorksharingEntryType.Metadata;
    
            records.Add(new JournalWorksharingEventLine(
                state.PhysicalLineNumber,
                line,
                state.CurrentBlock,
                entryType));
            return true;
        }

        return false;
    }

    /// <summary>
    /// UI-event prefixes generated from <see cref="JournalUiEventType"/> values.
    /// </summary>
    private static readonly string[] UiPrefixes =
        Enum.GetValues<JournalUiEventType>()
            .Where(type => type != JournalUiEventType.Unknown)
            .Select(type => $"Jrn.{type}")
            .ToArray();
}

/// <summary>
/// Mutable state used while building pass-1 logical records.
/// </summary>
internal sealed class JournalRecordBuilderState
{
    /// <summary>
    /// Gets or sets the number of command records seen during pass 1.
    /// </summary>
    /// <remarks>
    /// Kept for parser parity with legacy avior.
    /// </remarks>
    public int CommandCount { get; set; }

    /// <summary>
    /// Gets or sets the current timestamp-delimited block number.
    /// </summary>
    public int CurrentBlock { get; set; }

    /// <summary>
    /// Gets or sets the current system-information section type.
    /// </summary>
    public JournalSystemInformationType CurrentSystemInformationType { get; set; } =
        JournalSystemInformationType.Unknown;

    /// <summary>
    /// Gets or sets the active startup system-information section (before the OS section).
    /// </summary>
    public JournalSystemInformationType CurrentStartupInformationType { get; set; } =
        JournalSystemInformationType.Unknown;

    /// <summary>
    /// Gets or sets whether parser is inside a Log Summary diagnostic block.
    /// </summary>
    public bool LogSummaryStarted { get; set; }

    /// <summary>
    /// Gets or sets the number of Log Summary blocks seen so far.
    /// </summary>
    public int LogSummaryCount { get; set; }

    /// <summary>
    /// Gets or sets the position assigned to the current Log Summary block.
    /// </summary>
    public LogSummaryPosition CurrentLogSummaryPosition { get; set; } = LogSummaryPosition.Unknown;

    /// <summary>
    /// Gets or sets whether the immediately preceding timestamp was "Journal Exit".
    /// </summary>
    public bool LastTimeStampWasJournalExit { get; set; }

    /// <summary>
    /// Gets or sets the current 1-based physical line number being processed.
    /// </summary>
    public int PhysicalLineNumber { get; set; }

    /// <summary>
    /// Gets or sets whether parser has entered system-information comment sections.
    /// </summary>
    public bool SystemInformationStarted { get; set; }

    /// <summary>
    /// Gets or sets whether parser is inside a Revit Graphics Information section.
    /// </summary>
    public bool RevitGraphicsInformationStarted { get; set; }

    /// <summary>
    /// Gets or sets whether the first Revit Graphics Information block has been processed.
    /// </summary>
    public bool RevitGraphicsInformationProcessed { get; set; }
}

/// <summary>
/// Result of parser pass 1 (record building/classification).
/// </summary>
internal sealed class JournalRecordBuilderResult
{
    /// <summary>
    /// Initializes a pass-1 result container.
    /// </summary>
    /// <param name="records">Built logical records.</param>
    /// <param name="blockCount">Final block count after processing all input lines.</param>
    public JournalRecordBuilderResult(IReadOnlyList<JournalLine> records, int blockCount)
    {
        Records = records;
        BlockCount = blockCount;
    }

    /// <summary>
    /// Gets the total number of detected timestamp-delimited blocks.
    /// </summary>
    public int BlockCount { get; }

    /// <summary>
    /// Gets the built logical records in encounter order.
    /// </summary>
    public IReadOnlyList<JournalLine> Records { get; }
}