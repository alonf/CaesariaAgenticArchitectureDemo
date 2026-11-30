using System.Text.Json;
using Microsoft.Agents.AI.Workflows.Checkpointing;

namespace OperationsAgent.Api.Services;

/// <summary>
/// Where a checkpointed run stands, as the host's record says. The phase decides what a restarted
/// service may do with the run: only a run that was waiting at its gate is resumed.
/// </summary>
public enum RemediationRunPhase
{
    /// <summary>A step is running, or the run is between steps before or after the gate.</summary>
    Running,

    /// <summary>The run is parked at its approval gate, and the gate's checkpoint is on disk.</summary>
    Waiting,

    /// <summary>The operator answered, and the answer was recorded before the run was told.</summary>
    Decided,

    /// <summary>The run ended; the record is history.</summary>
    Finished
}

/// <summary>
/// The approval question a run parked at its gate: what the operator is shown, under which pending
/// approval id, and the checkpoint that holds the engine's side of the same question.
/// </summary>
/// <param name="RequestId">The engine's request id for the gate; a resumed run must raise the same one.</param>
/// <param name="ApprovalId">The pending approval id the Command Center answers; it survives the restart.</param>
/// <param name="Message">The question the operator is shown.</param>
/// <param name="Arguments">The capability arguments the question shows.</param>
/// <param name="RequestedAt">When the question was first asked.</param>
/// <param name="CheckpointId">The checkpoint taken at the gate - the one a restart resumes from.</param>
public sealed record RemediationGateRecord(
    string RequestId,
    string ApprovalId,
    string Message,
    IReadOnlyList<OperationsAgentToolArgument> Arguments,
    DateTimeOffset RequestedAt,
    string CheckpointId);

/// <summary>
/// How a finished run ended, as its report said.
/// </summary>
/// <param name="Status">The terminal status.</param>
/// <param name="Summary">The terminal summary.</param>
/// <param name="Resolved">Whether the asset ended in its effective target state.</param>
/// <param name="WorkItemId">The maintenance work item raised, if any.</param>
public sealed record RemediationRunOutcomeRecord(string Status, string Summary, bool Resolved, string? WorkItemId);

/// <summary>
/// The host's durable record of one checkpointed run, written beside the framework's checkpoints.
/// The checkpoint holds the engine's state; this holds everything the host owns and the engine does
/// not: the run's identity and definition, the plan and the revision it was validated against, the
/// gate's question and deadline, the operator's answer, and the rows the run view shows.
/// </summary>
public sealed record DurableRemediationRun
{
    /// <summary>The record format this service writes and reads.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Gets the record format version.</summary>
    public int Version { get; init; } = CurrentVersion;

    /// <summary>Gets the run identifier, which is also the checkpoint session id.</summary>
    public required string RunId { get; init; }

    /// <summary>Gets the asset the run remediates.</summary>
    public required string AssetId { get; init; }

    /// <summary>Gets the correlation identifier of the request that started the run.</summary>
    public required string CorrelationId { get; init; }

    /// <summary>Gets the definition the run started with.</summary>
    public required OperationsAgentWorkflowDefinitionSource Definition { get; init; }

    /// <summary>Gets, for a YAML run, the exact text the run was built from.</summary>
    public string? YamlSnapshot { get; init; }

    /// <summary>Gets, for a YAML run, the hash of <see cref="YamlSnapshot"/>, checked before the snapshot is rebuilt.</summary>
    public string? YamlSnapshotHash { get; init; }

    /// <summary>Gets when the run started.</summary>
    public required DateTimeOffset StartedAt { get; init; }

    /// <summary>Gets the run's absolute deadline, or <see langword="null"/> when it has none (a debugger was attached).</summary>
    public DateTimeOffset? Deadline { get; init; }

    /// <summary>Gets where the run stands.</summary>
    public required RemediationRunPhase Phase { get; init; }

    /// <summary>Gets the validate step's result.</summary>
    public RemediationAssessment? Assessment { get; init; }

    /// <summary>Gets the policy step's decision and the revision it was validated against.</summary>
    public RemediationPlan? Plan { get; init; }

    /// <summary>Gets the question the run parked at its gate.</summary>
    public RemediationGateRecord? Gate { get; init; }

    /// <summary>
    /// Gets the operator's recorded answer. It is history, never authority: a restarted service
    /// never loads it into a run, so an answer on disk can authorize nothing.
    /// </summary>
    public RemediationApproval? Decision { get; init; }

    /// <summary>Gets a value indicating whether a command had changed the asset when the record was written.</summary>
    public bool CommandExecuted { get; init; }

    /// <summary>Gets the run view's rows when the record was written.</summary>
    public IReadOnlyList<OperationsAgentWorkflowStep> Steps { get; init; } = [];

    /// <summary>Gets the run's resume marker, once it was resumed after a restart.</summary>
    public OperationsAgentWorkflowResume? Resume { get; init; }

    /// <summary>Gets how the run ended, once it finished.</summary>
    public RemediationRunOutcomeRecord? Outcome { get; init; }
}

/// <summary>
/// One run folder as it was found on disk: the record, or why it could not be read.
/// </summary>
/// <param name="RunId">The run identifier the folder is named after.</param>
/// <param name="Run">The record, when it could be read.</param>
/// <param name="Problem">Why the record could not be read, when it could not.</param>
internal sealed record StoredRemediationRun(string RunId, DurableRemediationRun? Run, string? Problem);

/// <summary>
/// The file store checkpointed remediation runs live in: one folder per run, holding the host's
/// record (<c>run.json</c>) and the framework's own <see cref="FileSystemJsonCheckpointStore"/>
/// (<c>checkpoints/</c>). One checkpoint store per run, because that store holds its index
/// exclusively and is not safe to share between concurrent runs. One process per store: the
/// first process to write takes an exclusive lock on the folder, so a second Operations Agent
/// pointed at the same folder can neither overwrite a live run's record nor retire its folder.
/// </summary>
public sealed class RemediationRunStore : IDisposable
{
    private const string RecordFileName = "run.json";
    private const string CheckpointFolderName = "checkpoints";
    private const string LockFileName = ".store.lock";
    private const int MoveAttempts = 5;
    private static readonly JsonSerializerOptions RecordJson = CreateRecordJson();
    private readonly Lock _gate = new();
    private FileStream? _lock;
    private volatile bool _closed;

    /// <summary>
    /// Initializes a new instance of the <see cref="RemediationRunStore"/> class. The folder is
    /// created on demand, when the first checkpointed run starts.
    /// </summary>
    /// <param name="rootDirectory">The folder that holds one sub-folder per checkpointed run.</param>
    public RemediationRunStore(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        RootDirectory = Path.GetFullPath(rootDirectory);
    }

    /// <summary>
    /// Gets the folder that holds one sub-folder per checkpointed run.
    /// </summary>
    public string RootDirectory { get; }

    /// <summary>
    /// Gets the default store folder: outside the repository, under the user's local application
    /// data, so a checkpoint is never committed and survives a clean of the build output.
    /// </summary>
    public static string DefaultRootDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Caesarea", "workflow-checkpoints");

    /// <summary>
    /// Writes a run's record atomically: the whole record goes to a temporary file that is flushed
    /// to disk and then moved over the previous record, so a crash leaves the old record or the new
    /// one, never half of either.
    /// </summary>
    /// <param name="run">The record to write.</param>
    /// <returns><see langword="false"/> when the store was closed because the service is stopping.</returns>
    /// <exception cref="IOException">The store is held by another process, or the write failed.</exception>
    internal bool TrySave(DurableRemediationRun run)
    {
        ArgumentNullException.ThrowIfNull(run);

        if (_closed)
        {
            return false;
        }

        EnsureAcquired();
        var directory = Directory.CreateDirectory(RunDirectory(run.RunId));
        var path = Path.Combine(directory.FullName, RecordFileName);
        var temporary = path + ".tmp";

        using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, run, RecordJson);
            stream.Flush(flushToDisk: true);
        }

        Replace(temporary, path);
        return true;
    }

    /// <summary>
    /// Takes the store for this process, creating the folder if needed. Only the process that holds
    /// the store writes to it, resumes from it, or retires folders in it.
    /// </summary>
    /// <returns><see langword="null"/> when the store is held by this process; otherwise why it is not.</returns>
    internal string? TryAcquire()
    {
        lock (_gate)
        {
            if (_lock is not null)
            {
                return null;
            }

            if (_closed)
            {
                return "the service is stopping.";
            }

            try
            {
                Directory.CreateDirectory(RootDirectory);
                _lock = new FileStream(Path.Combine(RootDirectory, LockFileName), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                return null;
            }
            catch (IOException)
            {
                return "another Operations Agent process is using the same checkpoint store.";
            }
            catch (UnauthorizedAccessException)
            {
                return "the checkpoint store's folder cannot be written.";
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the store's folder exists - there may be runs to resume.
    /// </summary>
    internal bool Exists => Directory.Exists(RootDirectory);

    /// <summary>
    /// Reads every run folder in the store. A folder whose record cannot be read is reported with
    /// the reason rather than skipped, so the panel can say so.
    /// </summary>
    /// <returns>The runs found, oldest folder first.</returns>
    /// <exception cref="IOException">The store's folder could not be listed.</exception>
    internal IReadOnlyList<StoredRemediationRun> LoadAll()
    {
        if (!Directory.Exists(RootDirectory))
        {
            return [];
        }

        List<StoredRemediationRun> runs = [];
        DirectoryInfo[] directories;

        try
        {
            directories = new DirectoryInfo(RootDirectory).GetDirectories();
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new IOException("The checkpoint store's folder could not be listed.", exception);
        }

        foreach (var directory in directories.OrderBy(folder => folder.CreationTimeUtc))
        {
            if (!IsRunId(directory.Name))
            {
                continue;
            }

            runs.Add(Read(directory));
        }

        return runs;
    }

    /// <summary>
    /// Opens the framework's checkpoint store for one run. The caller owns it and must dispose it.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <returns>The run's checkpoint store.</returns>
    internal FileSystemJsonCheckpointStore OpenCheckpoints(string runId)
    {
        EnsureAcquired();
        return new(new DirectoryInfo(Path.Combine(RunDirectory(runId), CheckpointFolderName)));
    }

    /// <summary>
    /// Deletes a run's folder - its record and its checkpoints - once it is no longer retained.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    internal void Delete(string runId)
    {
        // Only the process holding the store retires folders in it.
        if (_closed || _lock is null)
        {
            return;
        }

        try
        {
            var directory = RunDirectory(runId);

            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A folder still open elsewhere is retired by a later sweep; retention is housekeeping.
        }
    }

    /// <summary>
    /// Stops every further write. The service is stopping - gracefully or not - and whatever is on
    /// disk now is exactly what the next process will find, as it would be after a crash.
    /// </summary>
    internal void Close()
    {
        lock (_gate)
        {
            _closed = true;
            _lock?.Dispose();
            _lock = null;
        }
    }

    private void EnsureAcquired()
    {
        if (TryAcquire() is { } reason)
        {
            throw new IOException($"The checkpoint store is not available: {reason}");
        }
    }

    // The move that replaces the record is atomic, but an indexer or a virus scanner may hold the
    // old record for a moment; a short retry rides that out before the write fails closed.
    private static void Replace(string temporary, string path)
    {
        for (var attempt = 1; attempt < MoveAttempts; attempt++)
        {
            try
            {
                File.Move(temporary, path, overwrite: true);
                return;
            }
            catch (Exception exception) when (exception is IOException and not FileNotFoundException or UnauthorizedAccessException)
            {
                Thread.Sleep(20 * attempt);
            }
        }

        // The last attempt fails the write: the caller fails closed.
        File.Move(temporary, path, overwrite: true);
    }

    /// <inheritdoc />
    public void Dispose() => Close();

    private string RunDirectory(string runId) =>
        IsRunId(runId)
            ? Path.Combine(RootDirectory, runId)
            : throw new ArgumentException($"'{runId}' is not a run identifier.", nameof(runId));

    // Run ids are 32 lower-case hex digits; nothing else in the folder is a run.
    private static bool IsRunId(string value) =>
        value.Length == 32 && value.All(char.IsAsciiHexDigitLower);

    private static StoredRemediationRun Read(DirectoryInfo directory)
    {
        var path = Path.Combine(directory.FullName, RecordFileName);

        try
        {
            if (!File.Exists(path))
            {
                return new StoredRemediationRun(directory.Name, null, "The run's record (run.json) is missing.");
            }

            var text = File.ReadAllText(path);
            var run = JsonSerializer.Deserialize<DurableRemediationRun>(text, RecordJson);
            var problem = run switch
            {
                null => "The run's record (run.json) is empty.",
                { Version: not DurableRemediationRun.CurrentVersion } => $"The run's record has format version {run.Version}; this service reads version {DurableRemediationRun.CurrentVersion}.",
                _ when run.RunId != directory.Name => "The run's record names another run than the folder it is in.",
                _ => Incomplete(run, text)
            };

            return new StoredRemediationRun(directory.Name, problem is null ? run : null, problem);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or InvalidOperationException)
        {
            return new StoredRemediationRun(directory.Name, null, $"The run's record (run.json) could not be read ({exception.GetType().Name}).");
        }
    }

    // A record that parses but lacks what a run needs is as unreadable as one that does not parse:
    // it is reported, never guessed into a run. The definition mode is checked in the raw text,
    // because a missing mode would otherwise read as the code-built default.
    private static string? Incomplete(DurableRemediationRun run, string text)
    {
        using var document = JsonDocument.Parse(text);
        var hasMode = document.RootElement.TryGetProperty("definition", out var definition)
            && definition.ValueKind == JsonValueKind.Object
            && definition.TryGetProperty("mode", out var mode)
            && mode.ValueKind == JsonValueKind.String;

        return run switch
        {
            _ when string.IsNullOrWhiteSpace(run.AssetId) || string.IsNullOrWhiteSpace(run.CorrelationId) => "The run's record names no asset or correlation.",
            _ when run.Definition is null || !hasMode || !Enum.IsDefined(run.Definition.Mode) => "The run's record names no definition.",
            _ when !Enum.IsDefined(run.Phase) => "The run's record names no phase this service knows.",
            _ when run.StartedAt == default => "The run's record has no start time.",
            _ when run.Steps is null || run.Steps.Any(step => step is null || string.IsNullOrWhiteSpace(step.ExecutorId) || string.IsNullOrWhiteSpace(step.Status)) => "The run's record has unreadable step rows.",
            _ when run.Plan is { Request: null } || run.Assessment is { Request: null } or { Twin: null } => "The run's record has an incomplete plan or assessment.",
            _ when run.Phase == RemediationRunPhase.Finished && run.Outcome is not { Status: not null, Summary: not null } => "The run's record says it finished but records no outcome.",
            _ when run.Phase == RemediationRunPhase.Waiting && (run.Plan is null || !IsComplete(run.Gate)) => "The run's record says it is waiting but records no complete gate.",
            _ when run.Phase == RemediationRunPhase.Decided && (run.Decision is null || string.IsNullOrWhiteSpace(run.Decision.RequestId)) => "The run's record says it was answered but records no answer.",
            _ => null
        };
    }

    private static bool IsComplete(RemediationGateRecord? gate) =>
        gate is { Arguments: not null }
        && !string.IsNullOrWhiteSpace(gate.RequestId)
        && !string.IsNullOrWhiteSpace(gate.ApprovalId)
        && !string.IsNullOrWhiteSpace(gate.Message)
        && !string.IsNullOrWhiteSpace(gate.CheckpointId);

    private static JsonSerializerOptions CreateRecordJson()
    {
        var options = CaesareaJsonDefaults.CreateSerializerOptions();
        options.WriteIndented = true;
        return options;
    }
}
