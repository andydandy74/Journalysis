using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Journalysis.Core.Models;

/// <summary>
/// Base type for one parsed logical journal record.
/// </summary>
/// <remarks>
/// Instances are created during parsing. Navigation helpers rely on
/// <see cref="Journal"/> and <see cref="Index"/>, which are assigned by
/// <see cref="Journal"/> after construction.
/// </remarks>
public abstract class JournalLine
{
    /// <summary>
    /// Initializes a parsed journal record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    protected JournalLine(int number, string rawText, int block)
    {
        Number = number;
        RawText = rawText ?? throw new ArgumentNullException(nameof(rawText));
        Block = block;
    }

    private bool? _hasParsingError;
    private JournalLine? _next;
    private bool _nextInitialized;
    private JournalLine? _previous;
    private bool _previousInitialized;

    /// <summary>
    /// Gets all following records in the same journal.
    /// </summary>
    /// <returns>
    /// A snapshot of all records after this record, or an empty collection when unavailable.
    /// </returns>
    public IReadOnlyList<JournalLine> AllNext()
    {
        if (Journal is null || Index + 1 >= Journal.Lines.Count)
        {
            return Array.Empty<JournalLine>();
        }

        return Journal.Lines.Skip(Index + 1).ToArray();
    }

    /// <summary>
    /// Gets all following records of a specific type.
    /// </summary>
    /// <typeparam name="TLine">Requested line type.</typeparam>
    public IReadOnlyList<TLine> AllNextOfType<TLine>() where TLine : JournalLine =>
        AllNext().OfType<TLine>().ToArray();

    /// <summary>
    /// Gets all preceding records in the same journal.
    /// </summary>
    /// <returns>
    /// A snapshot of all records before this record, or an empty collection when unavailable.
    /// </returns>
    public IReadOnlyList<JournalLine> AllPrevious()
    {
        if (Journal is null || Index <= 0)
        {
            return Array.Empty<JournalLine>();
        }

        return Journal.Lines.Take(Index).ToArray();
    }

    /// <summary>
    /// Gets all preceding records of a specific type.
    /// </summary>
    /// <typeparam name="TLine">Requested line type.</typeparam>
    public IReadOnlyList<TLine> AllPreviousOfType<TLine>() where TLine : JournalLine =>
        AllPrevious().OfType<TLine>().ToArray();

    /// <summary>
    /// Gets the timestamp-delimited block number for this record.
    /// </summary>
    public int Block { get; }

    /// <summary>
    /// Gets the timestamp for this record's block.
    /// </summary>
    /// <returns>
    /// Block timestamp when available; otherwise <see langword="null"/>.
    /// </returns>
    public DateTime? GetDateTimeOfBlock() => Journal?.GetDateTimeByBlock(Block);

    /// <summary>
    /// Gets up to <paramref name="count"/> records immediately after this one, in encounter order.
    /// </summary>
    /// <param name="count">Maximum number of following records to return.</param>
    /// <returns>A snapshot of up to <paramref name="count"/> following records.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
    /// <remarks>
    /// Returns an empty snapshot when this record has no owning journal or no following records.
    /// Unlike <see cref="AllNext"/>, this does not materialize the entire suffix.
    /// </remarks>
    public IReadOnlyList<JournalLine> GetNextLines(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        if (Journal is null || Index + 1 >= Journal.Lines.Count || count == 0)
        {
            return Array.Empty<JournalLine>();
        }

        var result = new JournalLine[Math.Min(count, Journal.Lines.Count - Index - 1)];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = Journal.Lines[Index + 1 + index];
        }

        return result;
    }

    /// <summary>
    /// Gets up to <paramref name="count"/> records immediately before this one, in encounter order.
    /// </summary>
    /// <param name="count">Maximum number of preceding records to return.</param>
    /// <returns>A snapshot of up to <paramref name="count"/> preceding records.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
    /// <remarks>
    /// Returns an empty snapshot when this record has no owning journal or no preceding records.
    /// Unlike <see cref="AllPrevious"/>, this does not materialize the entire prefix.
    /// </remarks>
    public IReadOnlyList<JournalLine> GetPreviousLines(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        if (Journal is null || Index <= 0 || count == 0)
        {
            return Array.Empty<JournalLine>();
        }

        var result = new JournalLine[Math.Min(count, Index)];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = Journal.Lines[Index - result.Length + index];
        }

        return result;
    }

    /// <summary>
    /// Gets whether this record has a recoverable parsing error.
    /// </summary>
    /// <remarks>
    /// Returns <see langword="false"/> when this record has no owning journal.
    /// Once a journal is assigned, the value is computed on first access and cached.
    /// </remarks>
    public bool HasParsingError
    {
        get
        {
            if (Journal is null)
            {
                return false;
            }

            return _hasParsingError ??= Journal.ParsingErrors.Any(
                error => ReferenceEquals(error.JournalLine, this));
        }
    }

    /// <summary>
    /// Gets the zero-based index of this record in <see cref="Journal.Lines"/>.
    /// </summary>
    public int Index { get; internal set; }

    /// <summary>
    /// Gets the parent journal that owns this record.
    /// </summary>
    [JsonIgnore]
    public Journal? Journal { get; internal set; }

    /// <summary>
    /// Gets the semantic record category independently of concrete C# type names.
    /// </summary>
    public abstract JournalLineKind Kind { get; }

    /// <summary>
    /// Gets the next record in the same journal.
    /// </summary>
    /// <remarks>
    /// Returns <see langword="null"/> when no owning journal or next record exists.
    /// Once a journal is assigned, the result is computed on first access and
    /// cached, including when the result is <see langword="null"/>.
    /// </remarks>
    [JsonIgnore]
    public JournalLine? Next
    {
        get
        {
            if (Journal is null)
            {
                return null;
            }

            if (!_nextInitialized)
            {
                _next = Index + 1 < Journal.Lines.Count
                    ? Journal.Lines[Index + 1]
                    : null;
                _nextInitialized = true;
            }

            return _next;
        }
    }

    /// <summary>
    /// Gets the next record of a specific type.
    /// </summary>
    /// <typeparam name="TLine">Requested line type.</typeparam>
    /// <returns>The first following record of type <typeparamref name="TLine"/>, or <see langword="null"/>.</returns>
    public TLine? NextOfType<TLine>() where TLine : JournalLine =>
        AllNextOfType<TLine>().FirstOrDefault();

    /// <summary>
    /// Gets the original physical line number in the source file.
    /// </summary>
    public int Number { get; }

    /// <summary>
    /// Gets the previous record in the same journal.
    /// </summary>
    /// <remarks>
    /// Returns <see langword="null"/> when no owning journal or previous record exists.
    /// Once a journal is assigned, the result is computed on first access and
    /// cached, including when the result is <see langword="null"/>.
    /// </remarks>
    [JsonIgnore]
    public JournalLine? Previous
    {
        get
        {
            if (Journal is null)
            {
                return null;
            }

            if (!_previousInitialized)
            {
                _previous = Index > 0
                    ? Journal.Lines[Index - 1]
                    : null;
                _previousInitialized = true;
            }

            return _previous;
        }
    }

    /// <summary>
    /// Gets the previous record of a specific type.
    /// </summary>
    /// <typeparam name="TLine">Requested line type.</typeparam>
    /// <returns>The last preceding record of type <typeparamref name="TLine"/>, or <see langword="null"/>.</returns>
    public TLine? PreviousOfType<TLine>() where TLine : JournalLine =>
        AllPreviousOfType<TLine>().LastOrDefault();

    /// <summary>
    /// Gets the raw journal text for this logical record.
    /// </summary>
    /// <remarks>
    /// During first-pass parsing, continuation lines may be appended to this value.
    /// </remarks>
    public string RawText { get; internal set; }

    /// <summary>
    /// Returns the name of the concrete record type.
    /// </summary>
    public override string ToString() => GetType().Name;
}

/// <summary>
/// Parsed <c>Jrn.AddInEvent</c> record.
/// Contains add-in-provided playback-relevant event text.
/// </summary>
public sealed class JournalAddinEventLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalAddinEventLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalAddinEventLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.AddinEvent;

    /// <summary>
    /// Gets or sets the extracted add-in message payload.
    /// </summary>
    public string? MessageText { get; set; }
}

/// <summary>
/// Parsed add-in metadata comment recorded by Revit 2025 and later.
/// </summary>
/// <remarks>
/// The three observed forms ([Jrn.DisabledUserAddIn], [Jrn.AddInManifest], and
/// [Jrn.AddInDynamicUpdate]) share only the add-in ID; all other recorded values
/// are kept in <see cref="Attributes"/>. <see cref="Type"/> identifies the source
/// marker, and <see cref="LoadTimeSeconds"/> is populated only for manifest records.
/// </remarks>
public sealed class JournalAddinDataLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalAddinDataLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    /// <param name="type">The add-in data marker this record was parsed from.</param>
    public JournalAddinDataLine(
        int number,
        string rawText,
        int block,
        JournalAddinDataType type)
        : base(number, rawText, block)
    {
        Type = type;
    }

    /// <summary>
    /// Gets the add-in ID shared by all add-in data records.
    /// </summary>
    public string? AddInId { get; set; }

    /// <summary>
    /// Gets all <c>Rvt.Attr.*</c> values recorded on the line, keyed by attribute name.
    /// </summary>
    /// <remarks>
    /// The add-in ID is also available on <see cref="AddInId"/>. For manifest records,
    /// the trailing load time is exposed separately on <see cref="LoadTimeSeconds"/> and
    /// removed from the <c>AddInLoadFailureMessage</c> value.
    /// </remarks>
    public Dictionary<string, string> Attributes { get; } = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.AddinData;

    /// <summary>
    /// Gets or sets the add-in load time in seconds, parsed from the trailing payload
    /// of a <c>[Jrn.AddInManifest]</c> record.
    /// </summary>
    public double? LoadTimeSeconds { get; set; }

    /// <summary>
    /// Gets the type of add-in data record, derived from its journal marker.
    /// </summary>
    public JournalAddinDataType Type { get; }
}

/// <summary>
/// Parsed <c>ANTECEDENT:</c> diagnostic breadcrumb block.
/// </summary>
/// <remarks>
/// Revit writes an ANTECEDENT header immediately before a DBG_ERROR, DBG_WARN, or
/// DBG_INFO timestamp to capture the state, active commands, and open transactions
/// leading up to the diagnostic. Pass 1 merges the header with its consecutive
/// breadcrumb lines into one record; those lines are exposed through <see cref="Entries"/>.
/// When the block is immediately followed by a debug timestamp, <see cref="DiagnosticLine"/>
/// links to it and the timestamp links back through
/// <see cref="JournalTimeStampLine.AntecedentLine"/>.
/// </remarks>
public sealed class JournalAntecedentLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalAntecedentLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalAntecedentLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <summary>
    /// Gets or sets the debug timestamp immediately following this antecedent block, when linked.
    /// </summary>
    /// <remarks>
    /// Linked only when the very next journal record is a timestamp carrying a DBG_ERROR,
    /// DBG_WARN, or DBG_INFO marker; otherwise this stays <see langword="null"/>.
    /// </remarks>
    [JsonIgnore]
    public JournalTimeStampLine? DiagnosticLine { get; set; }

    /// <summary>
    /// Gets the breadcrumb text lines recorded after the <c>ANTECEDENT:</c> header, in order.
    /// </summary>
    public List<string> Entries { get; } = [];

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.Antecedent;
}

/// <summary>
/// Parsed API success/error message comment (<c>API_SUCCESS</c> / <c>API_ERROR</c>).
/// </summary>
public sealed class JournalApiMessageLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalApiMessageLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    /// <param name="isError">Whether the message is an API error rather than an API success.</param>
    public JournalApiMessageLine(int number, string rawText, int block, bool isError) : base(number, rawText, block)
    {
        IsError = isError;
    }

    /// <summary>
    /// Gets whether this API message is marked as an error.
    /// </summary>
    public bool IsError { get; }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.ApiMessage;

    /// <summary>
    /// Gets or sets the extracted API message text inside braces.
    /// </summary>
    public string? MessageText { get; set; }

    /// <summary>
    /// Gets or sets the classified API message category.
    /// </summary>
    public JournalApiMessageType? MessageType { get; set; }
}

/// <summary>
/// Parsed <c>[Jrn.BasicFileInfo]</c> metadata comment.
/// </summary>
public sealed class JournalBasicFileInfoLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalBasicFileInfoLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalBasicFileInfoLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <summary>
    /// Gets or sets the extracted Revit build token.
    /// </summary>
    public string? Build { get; set; }

    /// <summary>
    /// Gets or sets the extracted central model path.
    /// </summary>
    public string? CentralModelPath { get; set; }

    /// <summary>
    /// Gets or sets the extracted file extension, for example <c>rfa</c>.
    /// </summary>
    public string? FileExtension { get; set; }

    /// <summary>
    /// Gets or sets file name extracted from <see cref="LastSavePath"/>.
    /// </summary>
    public string? FileName { get; set; }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.BasicFileInfo;

    /// <summary>
    /// Gets or sets the extracted last-save path.
    /// </summary>
    public string? LastSavePath { get; set; }

    /// <summary>
    /// Gets or sets locale text recorded when the model was saved.
    /// </summary>
    public string? Locale { get; set; }

    /// <summary>
    /// Gets or sets the extracted Revit version year, for example 2026.
    /// </summary>
    public int? Version { get; set; }

    /// <summary>
    /// Gets or sets worksharing mode text (for example: Central, Local, Not enabled).
    /// </summary>
    public string? Worksharing { get; set; }
}

/// <summary>
/// Parsed BIG_GAP comment marker flagging an unusually long delay between
/// consecutive recorded actions.
/// </summary>
/// <remarks>
/// Revit writes these markers when a process, command, or background operation
/// pauses long enough to be noticeable. The leading number is the elapsed time
/// in seconds, the number before the exclamation marker is the severity level,
/// and the trailing text names the action Revit was waiting on.
/// </remarks>
public sealed class JournalBigGapLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalBigGapLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalBigGapLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <summary>
    /// Gets or sets the name of the action Revit was waiting on when the delay occurred.
    /// </summary>
    public string? Action { get; set; }

    /// <summary>
    /// Gets or sets the recorded delay in seconds.
    /// </summary>
    public double DurationSeconds { get; set; }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.BigGap;

    /// <summary>
    /// Gets or sets the severity level Revit printed before the BIG_GAP marker.
    /// </summary>
    public int SeverityLevel { get; set; }
}

/// <summary>
/// Parsed <c>Jrn.Command</c> record for built-in Revit commands.
/// </summary>
public sealed class JournalCommandLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalCommandLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalCommandLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <summary>
    /// Gets or sets command description text.
    /// </summary>
    public string? CommandDescription { get; set; }

    /// <summary>
    /// Gets or sets built-in command ID (for example: <c>ID_APP_EXIT</c>).
    /// </summary>
    public string? CommandId { get; set; }

    /// <summary>
    /// Gets or sets the parsed command context type.
    /// </summary>
    public JournalCommandType? CommandType { get; set; }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.Command;
}

/// <summary>
/// Parsed comment record that does not match a more specific comment subtype.
/// </summary>
public sealed class JournalCommentLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalCommentLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalCommentLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.Comment;
}

/// <summary>
/// Parsed <c>Jrn.Data</c> playback data record.
/// </summary>
public sealed class JournalDataLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalDataLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalDataLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <summary>
    /// Gets or sets the data key.
    /// </summary>
    public string? Key { get; set; }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.Data;

    /// <summary>
    /// Gets parsed value tokens associated with <see cref="Key"/>.
    /// </summary>
    public List<string?> Values { get; } = [];
}

/// <summary>
/// Parsed <c>Jrn.Directive</c> record used for startup/session directives.
/// </summary>
public sealed class JournalDirectiveLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalDirectiveLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalDirectiveLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <summary>
    /// Gets or sets the directive key (for example: Version, Username).
    /// </summary>
    public string? Key { get; set; }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.Directive;

    /// <summary>
    /// Gets parsed value tokens associated with <see cref="Key"/>.
    /// </summary>
    public List<string?> Values { get; } = [];
}

/// <summary>
/// Parsed <c>[Jrn.ExternalEventExecution]</c> metadata comment.
/// </summary>
public sealed class JournalExternalEventLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalExternalEventLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalExternalEventLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <summary>
    /// Gets or sets the add-in ID recorded for the external event.
    /// </summary>
    public string? AddInId { get; set; }

    /// <summary>
    /// Gets or sets the add-in name recorded for the external event.
    /// </summary>
    public string? AddInName { get; set; }

    /// <summary>
    /// Gets or sets the add-in version recorded for the external event.
    /// </summary>
    public string? AddInVersion { get; set; }

    /// <summary>
    /// Gets or sets the name of the executed external event.
    /// </summary>
    public string? ExternalEventName { get; set; }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.ExternalEvent;

    /// <summary>
    /// Gets or sets the vendor description recorded for the external event.
    /// </summary>
    public string? VendorDescription { get; set; }

    /// <summary>
    /// Gets or sets the vendor ID recorded for the external event.
    /// </summary>
    public string? VendorId { get; set; }
}

/// <summary>
/// GUI resource-usage comment reporting the Windows GDI and User object counters
/// held by the Revit process at a point in the session.
/// </summary>
/// <remarks>
/// GDI objects have a 10,000-per-process budget: <see cref="Available"/> and
/// <see cref="Used"/> are complementary and always sum to 10,000. <see cref="User"/>
/// is a separate User-object counter and is not part of that budget.
/// </remarks>
public sealed class JournalGuiResourceUsageLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalGuiResourceUsageLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalGuiResourceUsageLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <summary>
    /// Gets or sets the number of GDI objects still available to the Revit process
    /// out of its 10,000-object budget.
    /// </summary>
    public int? Available { get; set; }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.GuiResourceUsage;

    /// <summary>
    /// Gets or sets the number of GDI objects currently allocated to the Revit process.
    /// Together with <see cref="Available"/> this always totals 10,000.
    /// </summary>
    public int? Used { get; set; }

    /// <summary>
    /// Gets or sets the number of User objects currently in use by the Revit process.
    /// This is a separate Windows counter and is not included in the GDI budget.
    /// </summary>
    public int? User { get; set; }
}

/// <summary>
/// Parsed <c>Jrn.Key</c> keyboard event record.
/// </summary>
/// <remarks>
/// The raw record also contains two numeric counters whose meaning has not been
/// established; they are not exposed on this model. Known key tokens are documented
/// by <see cref="JournalKeyboardKey"/>; unlisted tokens are preserved verbatim.
/// </remarks>
public sealed class JournalKeyboardEventLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalKeyboardEventLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalKeyboardEventLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <summary>
    /// Gets or sets the quoted keyboard token from the journal (for example:
    /// <c>VK_DOWN</c>, <c>CR</c>, <c>Tab</c>). The value stays a string so unrecognized
    /// tokens are not lost; see <see cref="JournalKeyboardKey"/> for the documented vocabulary.
    /// </summary>
    public string? Key { get; set; }
 
    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.KeyboardEvent;
}
 
/// <summary>
/// Parsed key/value line inside a "Log Summary" diagnostic block.
/// </summary>
/// <remarks>
/// Revit emits Log Summary blocks at startup (after "Journal Init") and at exit
/// (after "Journal Exit"). Each block is introduced by a "0:&lt; Log Summary"
/// timestamp comment and closed by a "BC: ..." timestamp comment. Lines with a
/// single leading dot introduce a group (for example ".ThreadPool"); lines with
/// three leading dots carry a counter or setting (for example
/// "...ParallelCores = 16"). Values may include a trailing parenthetical
/// annotation such as "1 (Enabled)".
/// Only records with EntryType = Entry carry Key/Value data; GroupHeader records
/// exist only to supply the Group name and are not interesting for counter analysis.
/// </remarks>
public sealed class JournalLogSummaryLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalLogSummaryLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    /// <param name="entryType">Whether this line is a group header or a key/value entry.</param>
    /// <param name="position">The Log Summary block this line belongs to.</param>
    public JournalLogSummaryLine(
        int number,
        string rawText,
        int block,
        JournalLogSummaryEntryType entryType,
        LogSummaryPosition position)
        : base(number, rawText, block)
    {
        EntryType = entryType;
        Position = position;
    }
 
    /// <summary>
    /// Gets the classification of this Log Summary line. Filter for Entry to get
    /// the records carrying counter/setting data.
    /// </summary>
    public JournalLogSummaryEntryType EntryType { get; }
 
    /// <summary>
    /// Gets or sets the name of the current group (without leading dots),
    /// set on both group headers and their entries.
    /// </summary>
    public string? Group { get; set; }
 
    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.LogSummary;
 
    /// <summary>
    /// Gets or sets the parsed key from an entry line (without leading dots);
    /// <see langword="null"/> for group headers.
    /// </summary>
    public string? Key { get; set; }
 
    /// <summary>
    /// Gets or sets whether this line belongs to the first (Startup) or last
    /// (Shutdown) Log Summary block of the journal; intermediate blocks have
    /// <see cref="LogSummaryPosition.Unknown"/>.
    /// </summary>
    public LogSummaryPosition Position { get; set; }
 
    /// <summary>
    /// Gets or sets the parsed value text, including any trailing parenthetical
    /// annotation; <see langword="null"/> for group headers.
    /// </summary>
    public string? Value { get; set; }
}
 
/// <summary>
/// Parsed memory-metrics comment with VM/RAM usage values.
/// </summary>
public sealed class JournalMemoryMetricsLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalMemoryMetricsLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalMemoryMetricsLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.MemoryMetrics;

    /// <summary>
    /// Gets or sets available RAM.
    /// </summary>
    public int? RamAvailable { get; set; }

    /// <summary>
    /// Gets or sets peak RAM.
    /// </summary>
    public int? RamPeak { get; set; }

    /// <summary>
    /// Gets or sets used RAM.
    /// </summary>
    public int? RamUsed { get; set; }

    /// <summary>
    /// Gets or sets available virtual memory.
    /// </summary>
    public int? VmAvailable { get; set; }

    /// <summary>
    /// Gets or sets peak virtual memory.
    /// </summary>
    public int? VmPeak { get; set; }

    /// <summary>
    /// Gets or sets used virtual memory.
    /// </summary>
    public int? VmUsed { get; set; }
}

/// <summary>
/// Parsed playback-relevant command line that does not match other command-like types.
/// </summary>
/// <remarks>
/// Observed tokens include <c>Dim Jrn</c> and <c>Set Jrn = CrsJournalScript</c>.
/// Other tokens should be reported so they can be documented here.
/// </remarks>
public sealed class JournalMiscCommandLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalMiscCommandLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalMiscCommandLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.MiscCommand;
}

/// <summary>
/// Parsed mouse event record (for example: move, click, wheel, scroll).
/// </summary>
public sealed class JournalMouseEventLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalMouseEventLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalMouseEventLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <summary>
    /// Gets parsed integer payload values for this mouse event.
    /// </summary>
    /// <remarks>
    /// Assumptions regarding the contents of the Data list: 
    /// [0] likely encodes button/state flags; [1] and [2] are likely X/Y coordinates.
    /// </remarks>
    public List<int> Data { get; } = [];

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.MouseEvent;

    /// <summary>
    /// Gets or sets parsed mouse event type token.
    /// </summary>
    public JournalMouseEventType? MouseEventType { get; set; }
}

/// <summary>
/// Parsed system-information key/value line inside a system-information section.
/// </summary>
/// <remarks>
/// The expected keys depend on <see cref="SystemInformationType"/>. The following
/// keys were observed in the supported journal format:
///
/// <list type="bullet">
/// <item>
/// <term><see cref="JournalSystemInformationType.OperatingSystem"/></term>
/// <description>
/// <c>BuildNumber</c>, <c>BuildType</c>, <c>Caption</c>, <c>CodeSet</c>,
/// <c>CountryCode</c>, <c>FreePhysicalMemory</c>,
/// <c>FreeSpaceInPagingFiles</c>, <c>FreeVirtualMemory</c>,
/// <c>MaxProcessMemorySize</c>, <c>OSLanguage</c>, <c>OSType</c>,
/// <c>ServicePackMajorVersion</c>, <c>ServicePackMinorVersion</c>,
/// <c>TotalVirtualMemorySize</c>, <c>TotalVisibleMemorySize</c>,
/// and <c>Version</c>.
/// </description>
/// </item>
///
/// <item>
/// <term><see cref="JournalSystemInformationType.Processor"/></term>
/// <description>
/// <c>AddressWidth</c>, <c>Architecture</c>, <c>Availability</c>,
/// <c>Caption</c>, <c>CurrentClockSpeed</c>, <c>DataWidth</c>,
/// <c>Description</c>, <c>Family</c>, <c>L2CacheSize</c>, <c>Level</c>,
/// <c>Manufacturer</c>, <c>MaxClockSpeed</c>, <c>Name</c>,
/// <c>ProcessorType</c>, <c>Role</c>, <c>SocketDesignation</c>,
/// <c>StatusInfo</c>, and <c>Version</c>.
/// </description>
/// </item>
///
/// <item>
/// <term><see cref="JournalSystemInformationType.VideoController"/></term>
/// <description>
/// <c>AdapterCompatibility</c>, <c>AdapterDACType</c>, <c>AdapterRAM</c>,
/// <c>Caption</c>, <c>CurrentBitsPerPixel</c>,
/// <c>CurrentHorizontalResolution</c>, <c>CurrentNumberOfColors</c>,
/// <c>CurrentRefreshRate</c>, <c>CurrentVerticalResolution</c>,
/// <c>Description</c>, <c>DriverDate</c>, <c>DriverVersion</c>,
/// <c>MaxRefreshRate</c>, <c>MinRefreshRate</c>, <c>Monochrome</c>,
/// <c>Name</c>, <c>VideoArchitecture</c>, <c>VideoMemoryType</c>,
/// <c>VideoModeDescription</c>, and <c>VideoProcessor</c>.
/// Multiple video-controller sections may occur.
/// </description>
/// </item>
///
/// <item>
/// <term><see cref="JournalSystemInformationType.Printer"/></term>
/// <description>
/// <c>Caption</c>, <c>Default</c>, <c>DeviceID</c>, <c>Direct</c>,
/// <c>DriverName</c>, <c>EnableBIDI</c>, <c>EnableDevQueryPrint</c>,
/// <c>HorizontalResolution</c>, <c>Local</c>, <c>Name</c>, <c>Network</c>,
/// <c>PortName</c>, <c>PrintJobDataType</c>, <c>PrintProcessor</c>,
/// <c>RawOnly</c>, <c>Shared</c>, <c>SpoolEnabled</c>, and
/// <c>VerticalResolution</c>.
/// Multiple printer entries may occur. The <c>Caption</c> key identifies
/// the beginning of a new printer entry.
/// </description>
/// </item>
///
/// <item>
/// <term><see cref="JournalSystemInformationType.PrinterConfiguration"/></term>
/// <description>
/// <c>Color</c>, <c>Copies</c>, <c>Description</c>, <c>DriverVersion</c>,
/// <c>Duplex</c>, <c>MediaType</c>, <c>Orientation</c>, <c>PaperLength</c>,
/// <c>PaperSize</c>, <c>PaperWidth</c>, <c>PrintQuality</c>,
/// <c>SpecificationVersion</c>, <c>XResolution</c>, and <c>YResolution</c>.
/// Multiple printer-configuration entries may occur. The <c>Color</c> key
/// identifies the beginning of a new printer-configuration entry.
/// </description>
/// </item>
/// <item>
/// <term><see cref="JournalSystemInformationType.RevitGraphicsInformation"/></term>
/// <description>
/// <c>Current Mode</c>, <c>Use Hardware</c>, <c>Use Overlays</c>,
/// <c>OGS Device Memory Size</c>, <c>DX Device</c>,
/// <c>Current driver version</c>, <c>Certified driver(s)</c>, and
/// <c>VIDEO CARD ENVIRONMENT</c>. Keys use either a colon or a
/// space-colon-space separator; an empty value is represented by
/// <see langword="null"/>. This section is not split into numbered items.
/// </description>
/// </item>
/// <item>
/// <term><see cref="JournalSystemInformationType.SystemSettings"/></term>
/// <description>
/// <c>multiCoreCharacteristic</c>, <c>isDotNetInstalled</c>,
/// <c>isAspNetInstalled</c>, <c>dotNetInstalledVersionString</c>, and
/// <c>isProcessUserModeExceptionPolicyDisabledForCallbackFilter</c>.
/// Raw lines use an inverted <c>value=key</c> layout; <see cref="Key"/> holds
/// the setting name and <see cref="Value"/> holds its value.
/// All lines share one <see cref="ItemNumber"/>, the first in the journal-wide
/// system-information sequence.
/// </description>
/// </item>
/// <item>
/// <term><see cref="JournalSystemInformationType.RevitLicense"/></term>
/// <description>
/// <c>License mode</c>, <c>Status</c>, <c>Type</c>, <c>Usage</c>,
/// <c>Behavior</c>, and <c>Expiration</c>. Introduced by a "Delayed start"
/// timestamp comment and split on the first ": "; <see cref="Value"/> may hold
/// localized text. All lines share one <see cref="ItemNumber"/>, following
/// <see cref="JournalSystemInformationType.SystemSettings"/> in the journal-wide sequence.
/// </description>
/// </item>
/// </list>
///
/// Each physical key/value line is represented by a separate
/// <see cref="JournalSystemInformationLine"/>. For repeated devices or
/// configurations, <see cref="ItemNumber"/> groups the lines belonging to the
/// same device or configuration. The journal may interrupt these sections with
/// timestamps or other record types.
/// </remarks>
public sealed class JournalSystemInformationLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalSystemInformationLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    /// <param name="systemInformationType">The system-information section type this record belongs to.</param>
    public JournalSystemInformationLine(
        int number,
        string rawText,
        int block,
        JournalSystemInformationType systemInformationType)
        : base(number, rawText, block)
    {
        SystemInformationType = systemInformationType;
    }

    /// <summary>
    /// Gets or sets parser-assigned section item number for multi-device sections.
    /// </summary>
    public int? ItemNumber { get; set; }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.SystemInformation;

    /// <summary>
    /// Gets or sets extracted key text.
    /// </summary>
    public string? Key { get; set; }

    /// <summary>
    /// Gets the current system-information section type.
    /// </summary>
    public JournalSystemInformationType SystemInformationType { get; }

    /// <summary>
    /// Gets or sets extracted value text.
    /// </summary>
    public string? Value { get; set; }
}

/// <summary>
/// Parsed multi-line TaskDialog comment.
/// </summary>
public sealed class JournalTaskDialogLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalTaskDialogLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalTaskDialogLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <summary>
    /// Gets or sets the standard buttons from the CommonButtons line, when present.
    /// </summary>
    public IReadOnlyList<JournalTaskDialogCommonButton>? CommonButtons { get; set; }

    /// <summary>
    /// Gets or sets the custom command links listed after Command Links:, when present.
    /// </summary>
    public IReadOnlyList<JournalTaskDialogCommandLink>? CommandLinks { get; set; }

    /// <summary>
    /// Gets or sets the custom buttons listed after Custom Buttons:, when present.
    /// </summary>
    public IReadOnlyList<JournalTaskDialogCustomButton>? CustomButtons { get; set; }

    /// <summary>
    /// Gets or sets the default button value from the DefaultButton line, either
    /// a command-link id or a standard button name, when present.
    /// </summary>
    public string? DefaultButton { get; set; }

    /// <summary>
    /// Gets or sets the dialog identifier from the Id line, when present.
    /// </summary>
    public string? DialogId { get; set; }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.TaskDialog;

    /// <summary>
    /// Gets or sets the clicked button label from the TaskDialogResult data line.
    /// </summary>
    public string? TaskDialogResult { get; set; }

    /// <summary>
    /// Gets or sets the data line that supplied <see cref="TaskDialogResult"/>, when available.
    /// </summary>
    public JournalDataLine? TaskDialogResultLine { get; set; }

    /// <summary>
    /// Gets or sets the dialog message text, joined from all message lines with spaces.
    /// </summary>
    public string? Message { get; set; }
}

/// <summary>
/// A custom TaskDialog button with its recorded id and label text.
/// </summary>
/// <param name="Id">Recorded button id, for example 1001.</param>
/// <param name="Text">Recorded button label text.</param>
public sealed record JournalTaskDialogCommandLink(string Id, string Text);

/// <summary>
/// A custom button listed under Custom Buttons: with its recorded id and label text.
/// </summary>
/// <param name="Id">Recorded button id, for example 1001.</param>
/// <param name="Text">Recorded button label text.</param>
public sealed record JournalTaskDialogCustomButton(string Id, string Text);

/// <summary>
/// Parsed timestamp record that begins a new logical block.
/// </summary>
public sealed class JournalTimeStampLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalTimeStampLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalTimeStampLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <summary>
    /// Gets or sets the antecedent block immediately preceding this timestamp, when linked.
    /// </summary>
    /// <remarks>
    /// Set only when this timestamp carries a DBG_ERROR, DBG_WARN, or DBG_INFO marker and
    /// the immediately preceding journal record is a <see cref="JournalAntecedentLine"/>.
    /// </remarks>
    [JsonIgnore]
    public JournalAntecedentLine? AntecedentLine { get; set; }

    /// <summary>
    /// Gets or sets parsed timestamp value.
    /// </summary>
    public DateTime? DateTime { get; set; }

    /// <summary>
    /// Gets or sets optional timestamp description text.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets optional debug classification inferred from description prefixes.
    /// </summary>
    public JournalDebugInfoType? DebugInfoType { get; set; }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.TimeStamp;

    /// <summary>
    /// Gets or sets parsed timestamp marker type (C/E/H).
    /// </summary>
    public JournalTimeStampType? TimeStampType { get; set; }
}

/// <summary>
/// Parsed UI event record (Jrn.* UI interactions).
/// </summary>
public sealed class JournalUiEventLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalUiEventLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    public JournalUiEventLine(int number, string rawText, int block) : base(number, rawText, block)
    {
    }

    /// <summary>
    /// Gets parsed UI payload tokens extracted from event text.
    /// </summary>
    public List<string> Data { get; } = [];

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.UiEvent;

    /// <summary>
    /// Gets or sets parsed UI event type token.
    /// </summary>
    public JournalUiEventType? UiEventType { get; set; }
}

/// <summary>
/// Parsed worksharing SLOG event comment.
/// </summary>
public sealed class JournalWorksharingEventLine : JournalLine
{
    /// <summary>
    /// Initializes a parsed <see cref="JournalWorksharingEventLine"/> record.
    /// </summary>
    /// <param name="number">Original physical line number in the source file.</param>
    /// <param name="rawText">Raw (possibly merged) journal text for this record.</param>
    /// <param name="block">Timestamp-delimited block number this record belongs to.</param>
    /// <param name="entryType">The SLOG entry type (Event or Metadata).</param>
    public JournalWorksharingEventLine(
        int number,
        string rawText,
        int block,
        JournalWorksharingEntryType entryType)
        : base(number, rawText, block)
    {
        EntryType = entryType;
    }

    /// <summary>
    /// Gets or sets extracted worksharing timestamp.
    /// </summary>
    public DateTime? DateTime { get; set; }

    /// <summary>
    /// Gets the SLOG entry type (Event or Metadata).
    /// </summary>
    public JournalWorksharingEntryType EntryType { get; }

    /// <inheritdoc/>
    public override JournalLineKind Kind => JournalLineKind.WorksharingEvent;

    /// <summary>
    /// Gets or sets extracted worksharing session ID.
    /// </summary>
    public string? SessionId { get; set; }

    /// <summary>
    /// Gets or sets extracted worksharing event text payload.
    /// </summary>
    public string? Text { get; set; }
}