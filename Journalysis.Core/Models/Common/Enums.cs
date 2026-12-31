namespace Journalysis.Core.Models;

/// <summary>
/// Identifies the kind of add-in metadata recorded by an add-in data comment.
/// </summary>
/// <remarks>
/// These records are emitted by Revit 2025 and later as <c>[Jrn.DisabledUserAddIn]</c>,
/// <c>[Jrn.AddInManifest]</c>, and <c>[Jrn.AddInDynamicUpdate]</c> comments.
/// Use <see cref="Unknown"/> only for a marker that has not been recognized.
/// </remarks>
public enum JournalAddinDataType
{
    /// <summary>
    /// Unrecognized add-in data marker.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// An add-in that was not loaded because it was disabled in the Add-ins Manager
    /// (<c>[Jrn.DisabledUserAddIn]</c>).
    /// </summary>
    DisabledAddin,

    /// <summary>
    /// Add-in manifest data recorded while the add-in was loaded
    /// (<c>[Jrn.AddInManifest]</c>), including name, type, class, version, vendor,
    /// code-signing status, load-failure message, and load time.
    /// </summary>
    LoadedAddin,

    /// <summary>
    /// A third-party updater registration for an add-in
    /// (<c>[Jrn.AddInDynamicUpdate]</c>), including updater ID, name, and execution count.
    /// </summary>
    ThirdPartyUpdater
}

/// <summary>
/// Identifies how an add-in is registered by an add-in manifest.
/// </summary>
/// <remarks>
/// Derived from the <c>Rvt.Attr.AddInType</c> attribute of a loaded add-in record.
/// Use Unknown only when the attribute is missing or not recognized.
/// </remarks>
public enum AddinType
{
    /// <summary>
    /// Unrecognized or missing add-in type.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// An external application registered by the manifest.
    /// </summary>
    ExternalApplication,

    /// <summary>
    /// An external command registered by the manifest.
    /// </summary>
    ExternalCommand
}

/// <summary>
/// Identifies an API message category recognized by the journal parser.
/// </summary>
/// <remarks>
/// API message lines are journal comments that record API successes and API errors.
/// Classification is independent of whether the message is marked as an error.
/// These messages can be used to identify journals with API errors, extract loaded
/// add-in assemblies from pushbutton and startup messages, and find which add-ins
/// subscribed to Revit events.
/// </remarks>
public enum JournalApiMessageType
{
    /// <summary>
    /// Unrecognized API message pattern.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Message about adding a push button, typically to the Revit ribbon.
    /// </summary>
    AddedPushbutton,

    /// <summary>
    /// Message indicating an assembly version conflict.
    /// </summary>
    AssemblyVersionConflict,

    /// <summary>
    /// Message describing an exception condition during API or add-in execution.
    /// </summary>
    Exception,

    /// <summary>
    /// Message indicating external server registration.
    /// </summary>
    RegisteredExternalServer,

    /// <summary>
    /// Message indicating external service registration.
    /// </summary>
    RegisteredExternalService,

    /// <summary>
    /// Message indicating API command-event registration.
    /// </summary>
    RegisteringCommandEvent,

    /// <summary>
    /// Message indicating event registration.
    /// </summary>
    RegisteringEvent,

    /// <summary>
    /// Message indicating command ID replacement.
    /// </summary>
    ReplacingCommandId,

    /// <summary>
    /// Message indicating command ID restoration.
    /// </summary>
    RestoringCommandId,

    /// <summary>
    /// Message indicating startup of an external application.
    /// </summary>
    StartingExternalApplication,

    /// <summary>
    /// Message indicating startup of an external DB application.
    /// </summary>
    StartingExternalDbApplication,

    /// <summary>
    /// Message indicating API command-event unregistration.
    /// </summary>
    UnregisteringCommandEvent,

    /// <summary>
    /// Message indicating event unregistration.
    /// </summary>
    UnregisteringEvent,

    /// <summary>
    /// Message reporting that an API queue command could not be invoked in the
    /// current context, for example
    /// "API queue command &lt;id&gt; cannot be invoked in this context."
    /// </summary>
    CommandNotInvokable
}

/// <summary>
/// Identifies the context from which a journal command was started.
/// </summary>
/// <remarks>
/// These values are based on command-type strings observed in Revit journals.
/// Use a nullable property to represent commands whose type has not yet been parsed.
/// Unknown represents an unrecognized parsed value.
/// Only commands with a built-in Revit command ID are recorded here; add-in commands
/// typically appear as UI events instead.
/// </remarks>
public enum JournalCommandType
{
    /// <summary>
    /// Unrecognized command-context token parsed from the journal text.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Command started from an accelerator-key action.
    /// Typically includes keyboard-driven actions such as Cancel, Delete, or Undo.
    /// </summary>
    AccelKey,

    /// <summary>
    /// Command started from an internal Revit context.
    /// Commonly seen for startup-page display workflows and occasionally for other commands.
    /// </summary>
    Internal,

    /// <summary>
    /// Command started by a keyboard shortcut.
    /// </summary>
    KeyboardShortcut,

    /// <summary>
    /// Command started from Revit's project browser.
    /// </summary>
    ProjectBrowser,

    /// <summary>
    /// Command started from the print preview UI.
    /// </summary>
    PrintPreviewUi,

    /// <summary>
    /// Command started by clicking a control in the Revit ribbon.
    /// </summary>
    Ribbon,

    /// <summary>
    /// Command started by interacting with the Revit startup page.
    /// </summary>
    StartupPage,

    /// <summary>
    /// Command started by clicking a control in the status bar.
    /// </summary>
    StatusBar,

    /// <summary>
    /// Command started from the system menu.
    /// In observed journals, this has primarily been used for exiting Revit.
    /// </summary>
    SystemMenu,

    /// <summary>
    /// Command started by repeating the most recently used command.
    /// </summary>
    RepeatLastCommand,

    /// <summary>
    /// Command started from AutoCam, Revit's internal camera and view-transition
    /// engine. Covers animated camera movements, view interpolation and orientation
    /// updates produced by orbit, pan, zoom, or clicking a ViewCube face or corner.
    /// </summary>
    AutoCam,

    /// <summary>
    /// Command started from the ViewCube, the clickable, draggable 3D orientation
    /// widget on the canvas. Includes clicking a cube face such as Front, Top, or
    /// Right, clicking Home, and dragging to orbit a 3D view.
    /// </summary>
    ViewCube,

    /// <summary>
    /// Command started from the Navigation Bar, the floating toolbar beside the
    /// canvas that hosts SteeringWheels, Pan, Zoom, Orbit, and 3Dconnexion controls.
    /// Records button clicks and tool activations from that bar.
    /// </summary>
    NavigationBar
}

/// <summary>
/// Identifies a debug-message category attached to a timestamp.
/// </summary>
/// <remarks>
/// Parsed from known timestamp-description prefixes: DBG_ERROR, DBG_WARN, and DBG_INFO.
/// Use a nullable property to represent timestamps without a debug marker.
/// Unknown represents an unrecognized parsed value, not the absence of a marker.
/// </remarks>
public enum JournalDebugInfoType
{
    /// <summary>
    /// Unrecognized debug-info token.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Error diagnostic category.
    /// </summary>
    Error,

    /// <summary>
    /// Informational diagnostic category.
    /// </summary>
    Info,

    /// <summary>
    /// Warning diagnostic category.
    /// </summary>
    Warning
}

/// <summary>
/// Standard buttons recorded in a TaskDialog's CommonButtons line.
/// </summary>
/// <remarks>
/// Member names and values mirror Revit's Autodesk.Revit.UI.TaskDialogCommonButtons.
/// Unknown is a Journalysis fallback for button names not yet recognized.
/// </remarks>
public enum JournalTaskDialogCommonButton
{
    /// <summary>
    /// No common button.
    /// </summary>
    None = 0,

    /// <summary>
    /// OK button.
    /// </summary>
    Ok = 1,

    /// <summary>
    /// Yes button.
    /// </summary>
    Yes = 2,

    /// <summary>
    /// No button.
    /// </summary>
    No = 4,

    /// <summary>
    /// Cancel button.
    /// </summary>
    Cancel = 8,

    /// <summary>
    /// Retry button.
    /// </summary>
    Retry = 16,

    /// <summary>
    /// Close button.
    /// </summary>
    Close = 32,

    /// <summary>
    /// Button name not recognized by Journalysis. The value is deliberately
    /// outside Autodesk's power-of-two sequence so future API buttons do not collide.
    /// </summary>
    Unknown = 1_000_000
}

/// <summary>
/// Identifies the category of a parsed journal record.
/// </summary>
/// <remarks>
/// Categories are semantic classifications used by parsing and analysis layers, not strict
/// guarantees from Autodesk.
/// Each category corresponds to a JournalLine subtype. Command records only built-in
/// command IDs, while add-in interactions appear as UiEvent. Comment is the catch-all for
/// comment lines that do not match a more specific category. TimeStamp records start the
/// logical blocks used to group records, and WorksharingEvent lines mirror SLOG entries
/// also written to the central model's worksharing log.
/// </remarks>
public enum JournalLineKind
{
    /// <summary>
    /// Unrecognized record category.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Add-in journaling record (Jrn.AddInEvent), typically used by add-ins
    /// to persist playback-relevant actions.
    /// Use it to identify when and how often an add-in performed a given action.
    /// </summary>
    AddinEvent,

    /// <summary>
    /// Add-in metadata comment ([Jrn.DisabledUserAddIn], [Jrn.AddInManifest], or
    /// [Jrn.AddInDynamicUpdate]) recording a disabled add-in, its manifest details,
    /// or a third-party updater registration.
    /// Subtypes are documented by <see cref="JournalAddinDataType"/>.
    /// </summary>
    AddinData,

    /// <summary>
    /// Diagnostic breadcrumb block (<c>ANTECEDENT:</c>) recorded immediately before a
    /// DBG_ERROR, DBG_WARN, or DBG_INFO timestamp, capturing the state, active commands,
    /// and open transactions leading up to the diagnostic.
    /// </summary>
    Antecedent,

    /// <summary>
    /// API success/error message comment (API_SUCCESS / API_ERROR),
    /// including add-in registration, startup, and exception-related messages.
    /// Message categories are documented by <see cref="JournalApiMessageType"/>.
    /// </summary>
    ApiMessage,

    /// <summary>
    /// Basic file metadata comment ([Jrn.BasicFileInfo]), such as worksharing mode,
    /// central path, last save path, and locale.
    /// </summary>
    BasicFileInfo,

    /// <summary>
    /// BIG_GAP comment marker reporting an unusually long delay between consecutive
    /// recorded actions, with the delay in seconds, a severity level, and the action
    /// Revit was waiting on.
    /// </summary>
    BigGap,

    /// <summary>
    /// Built-in Revit command playback entry (Jrn.Command), including command context,
    /// description, and command ID.
    /// Only built-in command IDs are recorded here; add-in commands appear as UiEvent.
    /// </summary>
    Command,

    /// <summary>
    /// General comment record that is not classified as API message, basic file info,
    /// GUI resource usage, memory metrics, timestamp, or worksharing event. It is the
    /// catch-all category for comment lines and still contains data worth mining.
    /// </summary>
    Comment,

    /// <summary>
    /// Playback data record (Jrn.Data) containing a key and associated values
    /// used by Revit and add-ins.
    /// </summary>
    Data,

    /// <summary>
    /// Directive record (Jrn.Directive) that captures settings and startup/session
    /// metadata such as version and username.
    /// </summary>
    Directive,

    /// <summary>
    /// External-event execution comment ([Jrn.ExternalEventExecution]) recording
    /// the add-in that raised the event, its version and vendor, and the event name.
    /// </summary>
    ExternalEvent,

    /// <summary>
    /// GUI resource-usage comment reporting Windows GDI availability and usage
    /// counters and the current User-object count for the Revit process.
    /// </summary>
    GuiResourceUsage,

    /// <summary>
    /// Keyboard input playback record (Jrn.Key), typically special keys
    /// such as arrows, Enter, function keys, Ctrl, Shift, or Tab.
    /// Known key tokens are documented by <see cref="JournalKeyboardKey"/>.
    /// </summary>
    KeyboardEvent,
 
    /// <summary>
    /// Diagnostic Log Summary line recorded in startup and exit summary blocks,
    /// carrying a group header or a key/value counter.
    /// Line shapes are documented by <see cref="JournalLogSummaryEntryType"/>.
    /// </summary>
    LogSummary,
 
    /// <summary>
    /// Memory-usage comment containing VM/RAM availability, used, and peak metrics.
    /// </summary>
    MemoryMetrics,

    /// <summary>
    /// Playback-relevant command record that does not fit AddinEvent, Command, Data,
    /// Directive, KeyboardEvent, MouseEvent, or UiEvent classifications.
    /// </summary>
    MiscCommand,

    /// <summary>
    /// Mouse input playback record (for example, move, button up/down/double-click,
    /// wheel, and scroll) with numeric payload data.
    /// Action types are documented by <see cref="JournalMouseEventType"/>.
    /// </summary>
    MouseEvent,

    /// <summary>
    /// Structured system-information entry (hardware/OS/printer/video/processor data)
    /// extracted from system-information sections.
    /// Sections are documented by <see cref="JournalSystemInformationType"/>.
    /// </summary>
    SystemInformation,

    /// <summary>
    /// Multi-line TaskDialog comment recording a message, optional dialog id,
    /// standard buttons, optional command links, and an optional default button.
    /// Standard button names are documented by <see cref="JournalTaskDialogCommonButton"/>.
    /// </summary>
    TaskDialog,

    /// <summary>
    /// Timestamp comment that starts a new logical block and can carry a marker
    /// (C/E/H), datetime, debug tag, and optional description.
    /// Every timestamp begins a new block, which is the unit used to group records.
    /// </summary>
    TimeStamp,

    /// <summary>
    /// UI interaction playback record (Jrn.* UI events), such as ribbon, dialogs,
    /// project browser, view-state changes, and drag-drop actions.
    /// This is the main record of add-in invocations and dialog interactions.
    /// Event types are documented by <see cref="JournalUiEventType"/>.
    /// </summary>
    UiEvent,

    /// <summary>
    /// Worksharing event comment (SLOG) mirroring events also written to central-model
    /// worksharing logs, including session ID, timestamp, and text.
    /// Event terms are documented by <see cref="WorksharingLogEventType"/>; the session ID
    /// can be used to cross-reference the journal with its worksharing log.
    /// </summary>
    WorksharingEvent
}

/// <summary>
/// Identifies the line shape inside a "Log Summary" diagnostic block.
/// </summary>
/// <remarks>
/// Group headers start with a single dot (for example ".ThreadPool"); entry lines
/// start with three dots and use " = " (for example "...ParallelCores = 16").
/// Only Entry records carry Key/Value counter data.
/// </remarks>
public enum JournalLogSummaryEntryType
{
    /// <summary>
    /// Unrecognized Log Summary line.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Group header starting with a single dot (for example ".ThreadPool").
    /// Has no Key or Value; it only supplies the Group name for subsequent entries.
    /// </summary>
    GroupHeader,

    /// <summary>
    /// Counter or setting line starting with three dots and using " = "
    /// (for example "...ParallelCores = 16"). This is the only interesting
    /// Log Summary shape for data analysis because it carries Key and Value.
    /// </summary>
    Entry
}

/// <summary>
/// Identifies whether a Log Summary block is the first (startup) or last (shutdown)
/// summary block in a journal.
/// </summary>
public enum LogSummaryPosition
{
    /// <summary>
    /// Defensive default for an unassigned position; classified Log Summary lines
    /// always receive Startup, Body, or Shutdown.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// The first Log Summary block of the journal (startup).
    /// </summary>
    Startup,

    /// <summary>
    /// A Log Summary block that is neither the startup nor the shutdown block.
    /// </summary>
    Body,

    /// <summary>
    /// The Log Summary block immediately following a "Journal Exit" timestamp (shutdown).
    /// </summary>
    Shutdown
}

/// <summary>
/// Identifies one of the six memory metrics sampled from memory-metrics records.
/// </summary>
/// <remarks>
/// Values are reported in MB. Available metrics describe how much memory was free,
/// used/peak metrics describe consumption; lower available and higher used/peak values
/// indicate greater memory pressure.
/// </remarks>
public enum JournalMemoryMetric
{
    /// <summary>
    /// Available RAM in MB.
    /// </summary>
    RamAvailable,

    /// <summary>
    /// Used RAM in MB.
    /// </summary>
    RamUsed,

    /// <summary>
    /// Peak RAM in MB.
    /// </summary>
    RamPeak,

    /// <summary>
    /// Available virtual memory in MB.
    /// </summary>
    VmAvailable,

    /// <summary>
    /// Used virtual memory in MB.
    /// </summary>
    VmUsed,

    /// <summary>
    /// Peak virtual memory in MB.
    /// </summary>
    VmPeak
}

/// <summary>
/// Identifies one of the three GUI resource counters sampled from GUI resource-usage records.
/// </summary>
/// <remarks>
/// Values are object counts. GdiAvailable is the remaining share of the 10,000-object
/// GDI budget; GdiUsed and UserUsed are current GDI and User object counts.
/// </remarks>
public enum JournalGuiResourceMetric
{
    /// <summary>
    /// Available GDI objects out of the 10,000-object per-process budget.
    /// </summary>
    GdiAvailable,

    /// <summary>
    /// GDI objects currently in use by the Revit process.
    /// </summary>
    GdiUsed,

    /// <summary>
    /// User objects currently in use by the Revit process.
    /// </summary>
    UserUsed
}

/// <summary>
/// Identifies a mouse-related journal command.
/// </summary>
/// <remarks>
/// These are playback-relevant mouse-action tokens recorded in journal lines.
/// </remarks>
public enum JournalMouseEventType
{
    /// <summary>
    /// Unrecognized mouse-event token.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Left mouse button double-click.
    /// </summary>
    LButtonDblClk,

    /// <summary>
    /// Left mouse button pressed.
    /// </summary>
    LButtonDown,

    /// <summary>
    /// Left mouse button released.
    /// </summary>
    LButtonUp,

    /// <summary>
    /// Middle mouse button double-click.
    /// </summary>
    MButtonDblClk,

    /// <summary>
    /// Middle mouse button pressed.
    /// </summary>
    MButtonDown,

    /// <summary>
    /// Middle mouse button released.
    /// </summary>
    MButtonUp,

    /// <summary>
    /// Mouse movement event.
    /// </summary>
    MouseMove,

    /// <summary>
    /// Right mouse button double-click.
    /// </summary>
    RButtonDblClk,

    /// <summary>
    /// Right mouse button pressed.
    /// </summary>
    RButtonDown,

    /// <summary>
    /// Right mouse button released.
    /// </summary>
    RButtonUp,

    /// <summary>
    /// Scroll action event - possibly deprecated.
    /// </summary>
    Scroll,

    /// <summary>
    /// Mouse wheel action event.
    /// </summary>
    Wheel
}

/// <summary>
/// Identifies the system-information section containing a record.
/// </summary>
/// <remarks>
/// System-information sections are introduced by comments such as
/// "OPERATING SYSTEM INFORMATION:" and contain key/value hardware or environment data.
/// The startup "SystemSettings:" and "Delayed start" license sections use different
/// markers and their own key/value separators.
/// Revit Graphics Information sections are introduced by "Revit Graphics Information"
/// comments and use either a colon or a space-colon-space separator.
/// Printer, PrinterConfiguration, and VideoController sections may describe multiple
/// devices; those records are numbered consecutively within the section.
/// </remarks>
public enum JournalSystemInformationType
{
    /// <summary>
    /// Unrecognized system-information section.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Operating-system information section.
    /// </summary>
    OperatingSystem,

    /// <summary>
    /// Printer information section.
    /// </summary>
    Printer,

    /// <summary>
    /// Printer-configuration information section.
    /// </summary>
    PrinterConfiguration,

    /// <summary>
    /// Processor information section.
    /// </summary>
    Processor,

    /// <summary>
    /// Video-controller information section.
    /// </summary>
    VideoController,

    /// <summary>
    /// Revit Graphics Information section: graphics mode, hardware/overlay usage,
    /// video-card certification, and driver details.
    /// </summary>
    RevitGraphicsInformation,

    /// <summary>
    /// Startup system-settings section introduced by "SystemSettings:" after loadAllDB.
    /// </summary>
    SystemSettings,

    /// <summary>
    /// License details printed after "Delayed start" comment during startup.
    /// </summary>
    RevitLicense
}

/// <summary>
/// Identifies the literal timestamp marker found in the journal.
/// </summary>
/// <remarks>
/// Keep the literal enum member names to preserve parser fidelity with source text.
/// </remarks>
public enum JournalTimeStampType
{
    /// <summary>
    /// Unrecognized timestamp marker.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Comment/code-block information marker. Often used for internal comments,
    /// diagnostic notes, or background tracking entries.
    /// </summary>
    C,

    /// <summary>
    /// Event/execution marker. Often appears on interactive user actions such as
    /// UI commands, button clicks, and external add-in operations not logged
    /// under the core H category.
    /// </summary>
    E,

    /// <summary>
    /// Header/handle/hook marker. Often appears with higher-level directives,
    /// core calls, API entry points, or major system-handling events.
    /// </summary>
    H
}

/// <summary>
/// Identifies a UI journal command.
/// </summary>
/// <remarks>
/// Member names retain the journal tokens.
/// Descriptions reflect observed behavior rather than an exhaustive specification.
/// UI events are the main record of dialog interactions and add-in invocations,
/// for example an external command started from the ribbon.
/// </remarks>
public enum JournalUiEventType
{
    /// <summary>
    /// Unrecognized UI event token parsed from the journal text.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Appears to indicate making a view the active view.
    /// </summary>
    Activate,

    /// <summary>
    /// Opening or closing the Revit application menu.
    /// </summary>
    AppButtonEvent,

    /// <summary>
    /// Interaction with the project browser.
    /// </summary>
    Browser,

    /// <summary>
    /// Interaction with a check box in a dialog.
    /// </summary>
    CheckBox,

    /// <summary>
    /// Closing a view.
    /// </summary>
    Close,

    /// <summary>
    /// Interaction with a combo box in a dialog.
    /// </summary>
    ComboBox,

    /// <summary>
    /// Loading files via drag and drop.
    /// </summary>
    DropFiles,

    /// <summary>
    /// Interaction with a text field in a dialog.
    /// </summary>
    Edit,

    /// <summary>
    /// Interaction with a table-like control in a dialog,
    /// such as the compound structure editor.
    /// </summary>
    Grid,

    /// <summary>
    /// Interaction with a list box or drop-down list in a dialog.
    /// </summary>
    ListBox,

    /// <summary>
    /// Maximizing a view. Possibly deprecated.
    /// </summary>
    Maximize,

    /// <summary>
    /// Minimizing a view.  Possibly deprecated.
    /// </summary>
    Minimize,

    /// <summary>
    /// Activating or leaving the properties palette.
    /// </summary>
    PropertiesPalette,

    /// <summary>
    /// Interaction with a push button in a dialog.
    /// </summary>
    PushButton,

    /// <summary>
    /// Interaction with a radio button in a dialog.
    /// </summary>
    RadioButton,

    /// <summary>
    /// Restoring a minimized view. Possibly deprecated.
    /// </summary>
    Restore,

    /// <summary>
    /// Interaction with an element in the Revit ribbon.
    /// </summary>
    RibbonEvent,

    /// <summary>
    /// Status-bar tray interaction, observed when starting the selection filter.
    /// </summary>
    SBTrayAction,

    /// <summary>
    /// Reports the size of the active window.
    /// </summary>
    Size,

    /// <summary>
    /// Interaction with a slider control.
    /// </summary>
    SliderCtrl,

    /// <summary>
    /// Interaction with a tab in a dialog.
    /// </summary>
    TabCtrl,

    /// <summary>
    /// Interaction with a tree-view element in a dialog.
    /// </summary>
    TreeCtrl,

    /// <summary>
    /// Interaction with an element in the material editor.
    /// </summary>
    WidgetEvent
}

/// <summary>
/// Classifies SLOG lines in the journal as event lines or session metadata.
/// </summary>
/// <remarks>
/// SLOG comments mirror the worksharing events written to the central model's
/// worksharing log. Event lines carry a session ID, timestamp, and text such as
/// <c>&gt;Session</c>; metadata lines carry key/value pairs such as <c>build=</c>.
/// The session ID can be used to cross-reference a journal with its worksharing log.
/// </remarks>
public enum JournalWorksharingEntryType
{
    /// <summary>
    /// Not recognized.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// SLOG event with session ID, timestamp, and event text.
    /// </summary>
    Event,

    /// <summary>
    /// SLOG metadata line (e.g., build=..., user=..., host=...).
    /// </summary>
    Metadata
}

/// <summary>
/// Identifies how a model was opened or whether loading completed.
/// </summary>
/// <remarks>
/// Values mirror the loaded-model analysis workflow: open-attempt detection
/// (dialog/recent/drag-drop) followed by optional load-completion detection.
/// </remarks>
public enum LoadedModelEventType
{
    /// <summary>
    /// Unrecognized loaded-model event.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// The model was opened through a file-open dialog.
    /// </summary>
    OpenDialog,

    /// <summary>
    /// The model was opened through the recent-files interface.
    /// </summary>
    OpenRecent,

    /// <summary>
    /// The model was opened by dragging and dropping a file.
    /// </summary>
    OpenDragDrop,

    /// <summary>
    /// A load-completion marker was found for the model.
    /// </summary>
    Loaded
}

/// <summary>
/// Identifies the kind of worksharing session derived from its recorded events.
/// </summary>
/// <remarks>
/// Classification is heuristic and based on the presence of event markers such as
/// <c>&gt;Open</c>, <c>&gt;Open:Central</c>, <c>&gt;STC</c>, <c>&gt;WSD</c>, and
/// <c>.ReconnectInMiddle</c>.
/// </remarks>
public enum WorksharingSessionType
{
    /// <summary>
    /// The session could not be classified.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// The session opened a central model and the second event is an open marker,
    /// indicating a detached copy was created.
    /// </summary>
    CreateDetached,

    /// <summary>
    /// The session opened a model without opening the central model directly,
    /// indicating a local copy was created.
    /// </summary>
    CreateLocalCopy,

    /// <summary>
    /// The session synchronized with central without opening a model,
    /// indicating a new central model was created.
    /// </summary>
    CreateNewCentral,

    /// <summary>
    /// The session changed worksets without opening a model.
    /// </summary>
    ChooseWorksets,

    /// <summary>
    /// The session reconnected in the middle of an existing session.
    /// </summary>
    Reconnected,

    /// <summary>
    /// The session worked directly in the central model.
    /// </summary>
    WorkInCentral
}

/// <summary>
/// Identifies keyboard tokens observed in <c>Jrn.Key</c> playback records.
/// </summary>
/// <remarks>
/// Values mirror the raw tokens written by Revit so member names can be matched
/// directly against <see cref="JournalKeyboardEventLine.Key"/>. This is an observed,
/// non-exhaustive list; unlisted tokens are still preserved as strings. The enum
/// documents the vocabulary and is not used as the property type.
/// </remarks>
public enum JournalKeyboardKey
{
    /// <summary>Unrecognized keyboard token.</summary>
    Unknown = 0,

    /// <summary>Right arrow key.</summary>
    VK_RIGHT,

    /// <summary>Down arrow key.</summary>
    VK_DOWN,

    /// <summary>Left arrow key.</summary>
    VK_LEFT,

    /// <summary>Up arrow key.</summary>
    VK_UP,

    /// <summary>Carriage return (Enter).</summary>
    CR,

    /// <summary>Function key 1.</summary>
    VK_F1,

    /// <summary>Function key 2.</summary>
    VK_F2,

    /// <summary>Function key 3.</summary>
    VK_F3,

    /// <summary>Function key 4.</summary>
    VK_F4,

    /// <summary>Function key 5.</summary>
    VK_F5,

    /// <summary>Function key 6.</summary>
    VK_F6,

    /// <summary>Function key 7.</summary>
    VK_F7,

    /// <summary>Function key 8.</summary>
    VK_F8,

    /// <summary>Function key 9.</summary>
    VK_F9,

    /// <summary>Function key 10.</summary>
    VK_F10,

    /// <summary>Function key 11.</summary>
    VK_F11,

    /// <summary>Function key 12.</summary>
    VK_F12,

    /// <summary>Control modifier key.</summary>
    VK_CONTROL,

    /// <summary>Shift modifier key.</summary>
    VK_SHIFT,

    /// <summary>Tab key.</summary>
    Tab
}

/// <summary>
/// Identifies terms observed in worksharing log (<c>.slog</c>) event lines.
/// </summary>
/// <remarks>
/// Member names mirror the raw tokens where possible; <c>OpenCentral</c> represents
/// the token <c>Open:Central</c>. A leading <c>&gt;</c> marks the start of an action,
/// <c>&lt;</c> its conclusion, and <c>$</c> prefixes session IDs. Entries noted as not
/// processed by Journalysis are documented for recognition but are not used by analysis.
/// This enum documents the vocabulary; event text remains a string in the model.
/// </remarks>
public enum WorksharingLogEventType
{
    /// <summary>Unrecognized event token.</summary>
    Unknown = 0,

    /// <summary>Start of an action, for example <c>&gt;Open</c>.</summary>
    StartOfAction,

    /// <summary>Conclusion of an action, for example <c>&lt;Open</c>.</summary>
    ConclusionOfAction,

    /// <summary>Prefix for session IDs, for example <c>$78gre237</c>.</summary>
    SessionIdPrefix,

    /// <summary>Attempt acquire or relinquish partitions or elements. Not processed by Journalysis.</summary>
    AAoRPoE,

    /// <summary>Transparent borrowing for autojoin. Not processed by Journalysis.</summary>
    AJ,

    /// <summary>Meaning not documented in the source dictionary. Not processed by Journalysis.</summary>
    Auto,

    /// <summary>Revit crashing. Not processed by Journalysis.</summary>
    Crash,

    /// <summary>Show button of extended error dialog. Not processed by Journalysis.</summary>
    EED,

    /// <summary>End of transactions checks. Not processed by Journalysis.</summary>
    EOTC,

    /// <summary>Granting or denying editing requests. Not processed by Journalysis.</summary>
    ERN,

    /// <summary>Making an element editable. Not processed by Journalysis.</summary>
    ME,

    /// <summary>Opening the model.</summary>
    Open,

    /// <summary>Opening the central model. Raw token: <c>Open:Central</c>.</summary>
    OpenCentral,

    /// <summary>Opening a linked model.</summary>
    OpenLink,

    /// <summary>Starting a new session after connectivity was lost.</summary>
    ReconnectInMiddle,

    /// <summary>Using the Relinquish All command. Not processed by Journalysis.</summary>
    RelinquishAllMine,

    /// <summary>Reloading latest; may appear on its own or as a subaction of <c>STC</c>. Not processed by Journalysis.</summary>
    RL,

    /// <summary>Relinquish borrowed elements for autojoin. Not processed by Journalysis.</summary>
    ROB,

    /// <summary>Worksharing session.</summary>
    Session,

    /// <summary>Syncing with the central model.</summary>
    STC,

    /// <summary>Saving to the local copy.</summary>
    STL,

    /// <summary>Revit suggesting to sync with central. Not processed by Journalysis.</summary>
    SuggestSTC,

    /// <summary>Applying the worksharing configuration after opening the model.</summary>
    WSConfig,

    /// <summary>
    /// Worksharing dialog specifying which worksets to open or close. When the central
    /// model is set to ask on open, this appears in a separate session.
    /// </summary>
    WSD
}

/// <summary>
/// Identifies metadata keys recorded in worksharing log (<c>.slog</c>) session lines.
/// </summary>
/// <remarks>
/// These keys appear as <c>key=value</c> lines following a <c>&gt;Session</c> event.
/// Member names use PascalCase while the recorded keys are lower case. This enum
/// documents the vocabulary; metadata remains string-keyed in the model.
/// </remarks>
public enum WorksharingLogMetadataKey
{
    /// <summary>Unrecognized metadata key.</summary>
    Unknown = 0,

    /// <summary>Revit build of the worksharing session.</summary>
    Build,

    /// <summary>Path to the central model.</summary>
    Central,

    /// <summary>Computer name of the Revit session.</summary>
    Host,

    /// <summary>Journal path of the Revit session.</summary>
    Journal,

    /// <summary>Path to the local copy of the model. Not processed by Journalysis.</summary>
    Local,

    /// <summary>Server recorded for the session; exact meaning not documented in the source dictionary.</summary>
    Server,

    /// <summary>Username of the Revit session.</summary>
    User
}

/// <summary>
/// Identifies the file type a <see cref="WorksharingLog"/> was parsed from.
/// </summary>
/// <remarks>
/// <c>Slog</c> and <c>SlogBak</c> come from a case-insensitive suffix check on the
/// file path: <c>.slog.bak</c> is checked before <c>.slog</c>. Any other path, and
/// text parsed from a TextReader, yields <c>Unknown</c>. The extension affects only
/// this classification, not how the log text is parsed.
/// </remarks>
public enum WorksharingLogFileType
{
    /// <summary>The source was not a recognized worksharing log file, or was parsed from a TextReader.</summary>
    Unknown = 0,

    /// <summary>The source path ended with .slog.</summary>
    Slog,

    /// <summary>The source path ended with .slog.bak, a rotated worksharing log.</summary>
    SlogBak
}