using System;
using System.Collections.Generic;
using Journalysis.Core.Models;

/// <summary>
/// Represents one synchronize-with-central operation derived from session events.
/// </summary>
public sealed class SyncEvent
{
    /// <summary>
    /// Initializes a sync event.
    /// </summary>
    /// <param name="session">Session that owns this sync operation.</param>
    /// <param name="start">Timestamp of the <c>&gt;STC</c> marker.</param>
    /// <exception cref="ArgumentNullException"><paramref name="session"/> is <see langword="null"/>.</exception>
    public SyncEvent(WorksharingSession session, DateTime start)
    {
        ArgumentNullException.ThrowIfNull(session);

        Session = session;
        Start = start;
    }

    /// <summary>
    /// Gets the sync duration, when an end marker was recorded.
    /// </summary>
    public TimeSpan? Duration => End - Start;

    /// <summary>
    /// Gets the timestamp of the <c>&lt;STC</c> marker, when recorded.
    /// </summary>
    public DateTime? End { get; internal set; }

    /// <summary>
    /// Gets whether this sync operation participates in at least one detected overlap.
    /// </summary>
    /// <remarks>
    /// Overlaps are assigned to both participating events when the owning log's
    /// <c>SyncEventOverlaps</c> analysis runs; accessing a session's <c>SyncEvents</c>
    /// alone does not populate them.
    /// </remarks>
    public bool HasOverlaps => Overlaps.Count > 0;

    /// <summary>
    /// Gets the number of detected overlaps involving this sync operation.
    /// </summary>
    /// <remarks>See <see cref="Overlaps"/> for assignment timing.</remarks>
    public int OverlapCount => Overlaps.Count;

    /// <summary>
    /// Gets the detected overlap pairs involving this sync operation; empty when none were detected.
    /// </summary>
    /// <remarks>
    /// Assigned by the worksharing-log overlap analyzer on first log-level overlap analysis.
    /// Both events in a pair receive the same overlap. Events without an end marker are excluded,
    /// and touching endpoints count as overlaps. Never <see langword="null"/>.
    /// </remarks>
    public IReadOnlyList<SyncEventOverlap> Overlaps { get; internal set; } = Array.Empty<SyncEventOverlap>();

    /// <summary>
    /// Gets the number of reload-latest reads performed during this sync.
    /// </summary>
    public int ReloadLatestCount { get; internal set; }

    /// <summary>
    /// Gets the session that owns this sync operation.
    /// </summary>
    public WorksharingSession Session { get; }

    /// <summary>
    /// Gets the timestamp of the <c>&gt;STC</c> marker.
    /// </summary>
    public DateTime Start { get; }

    /// <summary>
    /// Returns the name of the <see cref="SyncEvent"/> type.
    /// </summary>
    public override string ToString() => nameof(SyncEvent);

    /// <summary>
    /// Gets whether the sync gave up waiting for the central root lock.
    /// </summary>
    public bool WasAborted { get; internal set; }
}