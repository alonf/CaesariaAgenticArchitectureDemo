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
/// exclusively and is not safe to share between concurrent runs.
/// </summary>
public sealed class RemediationRunStore
{
    private const string RecordFileName = "run.json";
    private const string CheckpointFolderName = "checkpoints";
    private static readonly JsonSerializerOptions RecordJson = CreateRecordJson();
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
    internal bool TrySave(DurableRemediationRun run)
    {
        ArgumentNullException.ThrowIfNull(run);

        if (_closed)
        {
            return false;
        }

        var directory = Directory.CreateDirectory(RunDirectory(run.RunId));
        var path = Path.Combine(directory.FullName, RecordFileName);
        var temporary = path + ".tmp";

        using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, run, RecordJson);
            stream.Flush(flushToDisk: true);
        }

        File.Move(temporary, path, overwrite: true);
        return true;
    }

    /// <summary>
    /// Reads every run folder in the store. A folder whose record cannot be read is reported with
    /// the reason rather than skipped, so the panel can say so.
    /// </summary>
    /// <returns>The runs found, oldest folder first.</returns>
    internal IReadOnlyList<StoredRemediationRun> LoadAll()
    {
        if (!Directory.Exists(RootDirectory))
        {
            return [];
        }

        List<StoredRemediationRun> runs = [];

        foreach (var directory in new DirectoryInfo(RootDirectory).GetDirectories().OrderBy(folder => folder.CreationTimeUtc))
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
    internal FileSystemJsonCheckpointStore OpenCheckpoints(string runId) =>
        new(new DirectoryInfo(Path.Combine(RunDirectory(runId), CheckpointFolderName)));

    /// <summary>
    /// Deletes a run's folder - its record and its checkpoints - once it is no longer retained.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    internal void Delete(string runId)
    {
        if (_closed)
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
    internal void Close() => _closed = true;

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

            var run = JsonSerializer.Deserialize<DurableRemediationRun>(File.ReadAllText(path), RecordJson);

            return run switch
            {
                null => new StoredRemediationRun(directory.Name, null, "The run's record (run.json) is empty."),
                { Version: not DurableRemediationRun.CurrentVersion } => new StoredRemediationRun(directory.Name, null, $"The run's record has format version {run.Version}; this service reads version {DurableRemediationRun.CurrentVersion}."),
                _ when run.RunId != directory.Name => new StoredRemediationRun(directory.Name, null, $"The run's record names run {run.RunId}, not the folder it is in."),
                _ => new StoredRemediationRun(directory.Name, run, null)
            };
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return new StoredRemediationRun(directory.Name, null, $"The run's record (run.json) could not be read: {exception.Message}");
        }
    }

    private static JsonSerializerOptions CreateRecordJson()
    {
        var options = CaesareaJsonDefaults.CreateSerializerOptions();
        options.WriteIndented = true;
        return options;
    }
}
