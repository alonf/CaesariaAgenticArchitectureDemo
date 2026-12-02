using System.Diagnostics;
using System.Globalization;
using System.Management;
using System.Runtime.Versioning;
using System.Text.Json;

namespace DemoControl.Web.Services;

/// <summary>
/// Where the Director finds the Aspire AppHost that owns the Operations Agent. The AppHost tells
/// the Director its own project path; without it the stack is not running under Aspire, and there
/// is no orchestrator to start the service again after it is killed. The control is for a local
/// presenter only: it is off outside Development, and the Director itself has no authentication.
/// </summary>
internal sealed class OperationsAgentRestartSettings
{
    /// <summary>The variable the AppHost sets on the Director to its own project file.</summary>
    public const string AppHostProjectVariable = "CAESAREA_APPHOST_PROJECT";

    /// <summary>The AppHost resource the control restarts - and the only one it touches.</summary>
    public const string ResourceName = "operationsagent-api";

    private readonly bool _isDevelopment;

    /// <summary>
    /// Initializes a new instance of the <see cref="OperationsAgentRestartSettings"/> class from the
    /// host and the environment the AppHost set.
    /// </summary>
    /// <param name="environment">The Director's host environment.</param>
    public OperationsAgentRestartSettings(IHostEnvironment environment)
        : this(environment.IsDevelopment(), Environment.GetEnvironmentVariable(AppHostProjectVariable), FindAspireCli())
    {
    }

    internal OperationsAgentRestartSettings(bool isDevelopment, string? appHostProject, string? aspireCli)
    {
        _isDevelopment = isDevelopment;
        AppHostProject = appHostProject;
        AspireCli = aspireCli;
    }

    public string? AppHostProject { get; }

    public string? AspireCli { get; }

    /// <summary>Gets why the control is unavailable, or <see langword="null"/> when it can run.</summary>
    public string? DisabledReason
    {
        get
        {
            if (!_isDevelopment)
            {
                return "Available only in local Development.";
            }

            if (AppHostProject is not { } project || !File.Exists(project))
            {
                return "The stack is not running under the Aspire AppHost, so nothing could start the Operations Agent again after a kill. Start it with the AppHost.";
            }

            return AspireCli is null ? "The Aspire CLI was found neither on PATH nor in the NuGet cache." : null;
        }
    }

    /// <summary>Gets the command that starts the resource by hand, for a status line after a failed start.</summary>
    public string ManualStartCommand => $"aspire resource {ResourceName} start --apphost \"{AppHostProject}\"";

    // The CLI is not always on PATH: the AppHost's `dotnet run` fetches it into the NuGet cache.
    private static string? FindAspireCli()
    {
        var executable = OperatingSystem.IsWindows() ? "aspire.exe" : "aspire";

        foreach (var directory in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator).Where(Path.IsPathFullyQualified))
        {
            var candidate = Path.Combine(directory, executable);

            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        var packages = Environment.GetEnvironmentVariable("NUGET_PACKAGES")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");

        if (!Directory.Exists(packages))
        {
            return null;
        }

        return new DirectoryInfo(packages)
            .EnumerateDirectories("aspire.cli.*")
            .SelectMany(package => package.EnumerateFiles(executable, SearchOption.AllDirectories))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .FirstOrDefault()?.FullName;
    }
}

/// <summary>
/// Runs the Aspire CLI against the AppHost that owns the Operations Agent.
/// </summary>
internal interface IAspireCli
{
    /// <summary>
    /// Runs one CLI command and returns its standard output.
    /// </summary>
    /// <param name="arguments">The command and its arguments; the AppHost is added.</param>
    /// <param name="timeout">How long the command may take before it is killed.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>The command's standard output.</returns>
    /// <exception cref="TimeoutException">The command did not finish in time and was killed.</exception>
    /// <exception cref="InvalidOperationException">The command failed.</exception>
    public Task<string> RunAsync(IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancellationToken);
}

/// <summary>
/// Opens a running process by id, with what identifies it.
/// </summary>
internal interface IResourceProcesses
{
    /// <summary>Gets why processes cannot be inspected here, or <see langword="null"/> when they can.</summary>
    public string? UnavailableReason { get; }

    /// <summary>
    /// Opens the process with this id, or <see langword="null"/> when none is running.
    /// </summary>
    /// <param name="processId">The process id.</param>
    /// <returns>The opened process; the caller disposes it.</returns>
    public IResourceProcess? Open(int processId);
}

/// <summary>
/// One opened process. Everything here describes the process behind this handle, so a process id
/// reused between the check and the kill cannot redirect the kill.
/// </summary>
internal interface IResourceProcess : IDisposable
{
    /// <summary>Gets the process id.</summary>
    public int Id { get; }

    /// <summary>Gets when the process behind this handle started.</summary>
    public DateTimeOffset StartTime { get; }

    /// <summary>Gets the command line of the process behind this handle, or <see langword="null"/> when it cannot be confirmed.</summary>
    public string? CommandLine { get; }

    /// <summary>Force-terminates the process behind this handle.</summary>
    public void Kill();

    /// <summary>Waits until the process behind this handle has exited.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes when the process has exited.</returns>
    public Task WaitForExitAsync(CancellationToken cancellationToken);
}

/// <summary>
/// The Aspire CLI as a child process, killed with its process tree when it overruns its timeout.
/// </summary>
internal sealed class AspireCli(OperationsAgentRestartSettings settings) : IAspireCli
{
    /// <inheritdoc />
    public async Task<string> RunAsync(IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(settings.AspireCli ?? throw new InvalidOperationException("The Aspire CLI was not found."))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        foreach (var argument in arguments.Concat(["--apphost", settings.AppHostProject!, "--non-interactive", "--nologo"]))
        {
            start.ArgumentList.Add(argument);
        }

        // The CLI writes no colour codes when it knows nobody is looking.
        start.Environment["NO_COLOR"] = "1";

        using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        budget.CancelAfter(timeout);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("The Aspire CLI could not be started.");

        try
        {
            var output = process.StandardOutput.ReadToEndAsync(budget.Token);
            var error = process.StandardError.ReadToEndAsync(budget.Token);
            await process.WaitForExitAsync(budget.Token);
            await Task.WhenAll(output, error);

            return process.ExitCode == 0
                ? await output
                : throw new InvalidOperationException($"aspire {arguments[0]} failed with exit code {process.ExitCode}: {(await error).Trim()} {(await output).Trim()}".Trim());
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"aspire {arguments[0]} did not finish within {timeout.TotalSeconds:0} seconds and was stopped.");
        }
    }
}

/// <summary>
/// Opens processes on Windows: the handle comes first, and the command line is read from
/// Win32_Process only for the process whose creation time matches that handle.
/// </summary>
internal sealed class ResourceProcesses : IResourceProcesses
{
    /// <inheritdoc />
    public string? UnavailableReason =>
        OperatingSystem.IsWindows() ? null : "Available on Windows only: the process is resolved from its Win32_Process command line.";

    /// <inheritdoc />
    public IResourceProcess? Open(int processId)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        Process process;

        try
        {
            process = Process.GetProcessById(processId);
        }
        catch (ArgumentException)
        {
            return null;
        }

        try
        {
            var startTime = new DateTimeOffset(process.StartTime);
            return new WindowsResourceProcess(process, startTime, ReadCommandLine(processId, startTime));
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception or ManagementException)
        {
            process.Dispose();
            return null;
        }
    }

    [SupportedOSPlatform("windows")]
    private static string? ReadCommandLine(int processId, DateTimeOffset startTime)
    {
        using var searcher = new ManagementObjectSearcher(
            $"SELECT CommandLine, CreationDate FROM Win32_Process WHERE ProcessId = {processId.ToString(CultureInfo.InvariantCulture)}");
        using var results = searcher.Get();
        using var result = results.Cast<ManagementBaseObject>().FirstOrDefault();

        if (result?["CreationDate"] is not string created)
        {
            return null;
        }

        // The same id with a different creation time is a different process.
        var creation = new DateTimeOffset(ManagementDateTimeConverter.ToDateTime(created));
        return (creation - startTime).Duration() <= TimeSpan.FromSeconds(1) ? result["CommandLine"] as string : null;
    }

    private sealed class WindowsResourceProcess(Process process, DateTimeOffset startTime, string? commandLine) : IResourceProcess
    {
        public int Id => process.Id;

        public DateTimeOffset StartTime => startTime;

        public string? CommandLine => commandLine;

        // The resource is one process; its tree is not this control's to end.
        public void Kill() => process.Kill(entireProcessTree: false);

        public Task WaitForExitAsync(CancellationToken cancellationToken) => process.WaitForExitAsync(cancellationToken);

        public void Dispose() => process.Dispose();
    }
}

/// <summary>
/// The Workflow beat's crash control: force-terminates the Operations Agent - no graceful
/// shutdown, so nothing in the service gets to tidy up - and asks the Aspire AppHost to start the
/// same resource again. The process is the one the AppHost reports for that resource; it is opened
/// first, and killed through that handle only after the command line of the process behind the
/// handle - matched by its start time - is confirmed to run the resource's own project. Service discovery is
/// untouched: the AppHost keeps the resource's endpoints and proxies them to the new process.
/// </summary>
internal sealed partial class OperationsAgentRestart(
    OperationsAgentRestartSettings settings,
    IAspireCli cli,
    IResourceProcesses processes,
    IHttpClientFactory httpClients,
    TimeProvider timeProvider,
    ILogger<OperationsAgentRestart> logger) : IDisposable
{
    /// <summary>The named client that probes the restarted service's health endpoint.</summary>
    public const string HealthClientName = "operationsagent-restart-health";

    private static readonly TimeSpan DescribeTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(60);
    private static readonly JsonSerializerOptions DescribeJson = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile string? _message;

    /// <summary>Gets why the control is unavailable, or <see langword="null"/> when it can run.</summary>
    public string? DisabledReason => settings.DisabledReason ?? processes.UnavailableReason;

    public bool Busy { get; private set; }

    public bool Error { get; private set; }

    public string? Message => _message;

    /// <summary>Raised whenever the status line changes, so an open page can redraw it.</summary>
    public event Action? Changed;

    /// <summary>
    /// Kills the Operations Agent process and starts it again through the AppHost. Every step is
    /// reported on the status line; a failure stops the sequence and says where - and, once the
    /// process is dead, that the service is down and how to start it.
    /// </summary>
    /// <param name="cancellationToken">Cancels the wait, not a kill that already happened.</param>
    /// <returns><see langword="true"/> when the service is running again and answering.</returns>
    public async Task<bool> KillAndRestartAsync(CancellationToken cancellationToken)
    {
        if (DisabledReason is { } reason)
        {
            Report(reason, error: true);
            return false;
        }

        if (!await _gate.WaitAsync(0, cancellationToken))
        {
            return false;
        }

        var correlationId = CorrelationIds.Create();
        var killed = false;
        Busy = true;

        try
        {
            Report("Resolving the Operations Agent process from the AppHost...");
            var before = await DescribeAsync(cancellationToken);

            if (before is not { State: "Running", ProcessId: { } processId })
            {
                throw new InvalidOperationException($"The AppHost reports the Operations Agent as {before?.State ?? "missing"}, not running; nothing was killed.");
            }

            using (var process = processes.Open(processId)
                ?? throw new InvalidOperationException($"Process {processId} is no longer running; nothing was killed."))
            {
                if (Mismatch(process, before) is { } mismatch)
                {
                    throw new InvalidOperationException($"Process {processId} {mismatch}; nothing was killed.");
                }

                RestartLog.ForcedRestartRequested(logger, processId, before.TargetPath ?? "unknown", correlationId);

                // A forced termination through the handle that was checked: no shutdown, like a crash.
                process.Kill();
                killed = true;
                using var exitBudget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                exitBudget.CancelAfter(TimeSpan.FromSeconds(15));
                await process.WaitForExitAsync(exitBudget.Token);
            }

            var killedAt = timeProvider.GetLocalNow();
            Report($"Killed process {processId} at {killedAt:HH:mm:ss} (forced, no shutdown). Waiting for the AppHost to see it exit...");
            await WaitForAsync(resource => resource.State is not "Running" || resource.ProcessId != processId, TimeSpan.FromSeconds(30), cancellationToken);

            Report("Starting the Operations Agent again through the AppHost (aspire resource start)...");
            await cli.RunAsync(["resource", OperationsAgentRestartSettings.ResourceName, "start"], StartTimeout, cancellationToken);
            var after = await WaitForAsync(resource => resource is { State: "Running", ProcessId: { } started } && started != processId, TimeSpan.FromSeconds(90), cancellationToken);

            await WaitForHealthAsync(cancellationToken);
            RestartLog.Restarted(logger, processId, after.ProcessId ?? 0, correlationId);
            Report($"Restarted: process {processId} was killed at {killedAt:HH:mm:ss}; the AppHost started process {after.ProcessId} at {timeProvider.GetLocalNow():HH:mm:ss}, on the same addresses.");
            return true;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            var failure = exception is OperationCanceledException ? "the wait was cancelled." : exception.Message;
            RestartLog.RestartFailed(logger, failure, correlationId);
            Report(killed
                ? $"The Operations Agent was killed and is DOWN: {failure} Start it from the Aspire dashboard (operationsagent-api, Start) or run: {settings.ManualStartCommand}"
                : $"Kill and restart stopped: {failure}",
                error: true);
            return false;
        }
        finally
        {
            Busy = false;
            _gate.Release();
            Changed?.Invoke();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _gate.Dispose();

    /// <summary>Replaces the status line, for a follow-up the page performs itself.</summary>
    /// <param name="message">The new status line.</param>
    /// <param name="error">Whether the line reports a failure.</param>
    public void Report(string message, bool error = false)
    {
        _message = message;
        Error = error;
        Changed?.Invoke();
    }

    // The resource's own project must be what the process runs: its assembly under a `dotnet`
    // host, or its own apphost executable. A host executable alone (dotnet.exe) proves nothing.
    // The command line is the one of the process behind the opened handle (matched by its start
    // time), so the process that is killed is the process that was checked.
    internal static string? Mismatch(IResourceProcess process, AspireResource resource)
    {
        if (resource.TargetPath is not { Length: > 0 } assembly)
        {
            return "cannot be matched: the AppHost reports no project target for the resource";
        }

        if (process.CommandLine is not { } commandLine)
        {
            return "has no command line that can be confirmed for this process";
        }

        var ownExecutable = Path.ChangeExtension(assembly, OperatingSystem.IsWindows() ? ".exe" : null);
        var runsAssembly = commandLine.Contains(assembly, StringComparison.OrdinalIgnoreCase);
        var runsOwnExecutable = string.Equals(resource.ExecutablePath, ownExecutable, StringComparison.OrdinalIgnoreCase)
            && commandLine.Contains(ownExecutable, StringComparison.OrdinalIgnoreCase);

        return runsAssembly || runsOwnExecutable
            ? null
            : $"does not run the resource's own project ({Path.GetFileName(assembly)})";
    }

    private async Task<AspireResource> WaitForAsync(Func<AspireResource, bool> condition, TimeSpan budget, CancellationToken cancellationToken)
    {
        var deadline = timeProvider.GetUtcNow() + budget;

        while (timeProvider.GetUtcNow() < deadline)
        {
            if (await DescribeAsync(cancellationToken) is { } resource && condition(resource))
            {
                return resource;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
        }

        throw new TimeoutException($"The AppHost did not report the expected Operations Agent state within {budget.TotalSeconds:0} seconds.");
    }

    private async Task WaitForHealthAsync(CancellationToken cancellationToken)
    {
        using var client = httpClients.CreateClient(HealthClientName);
        var deadline = timeProvider.GetUtcNow() + TimeSpan.FromSeconds(60);

        while (timeProvider.GetUtcNow() < deadline)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
                request.Headers.Add(CorrelationHeaderNames.XCorrelationId, CorrelationIds.Create());
                using var response = await client.SendAsync(request, cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
            {
                // The new process is still starting.
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
        }

        throw new TimeoutException("The restarted Operations Agent did not answer its health check within 60 seconds.");
    }

    private async Task<AspireResource?> DescribeAsync(CancellationToken cancellationToken)
    {
        var output = await cli.RunAsync(["describe", OperationsAgentRestartSettings.ResourceName, "--format", "json"], DescribeTimeout, cancellationToken);
        var start = output.IndexOf('{', StringComparison.Ordinal);

        if (start < 0)
        {
            throw new InvalidOperationException("The Aspire CLI did not describe the Operations Agent resource.");
        }

        var described = JsonSerializer.Deserialize<AspireDescription>(output[start..], DescribeJson);
        var resource = described?.Resources?.FirstOrDefault(candidate => candidate.DisplayName == OperationsAgentRestartSettings.ResourceName);

        if (resource is null)
        {
            return null;
        }

        int? processId = resource.Properties?.TryGetValue("executable.pid", out var pid) == true
            && pid.ValueKind == JsonValueKind.Number && pid.TryGetInt32(out var value) ? value : null;
        return new AspireResource(
            resource.State ?? "Unknown", processId, Property(resource, "executable.path"), Property(resource, "project.targetPath"));
    }

    private static string? Property(AspireDescribedResource resource, string name) =>
        resource.Properties?.TryGetValue(name, out var value) == true && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>What the AppHost reports for the resource.</summary>
    internal sealed record AspireResource(string State, int? ProcessId, string? ExecutablePath, string? TargetPath);

    private sealed record AspireDescription(IReadOnlyList<AspireDescribedResource>? Resources);

    private sealed record AspireDescribedResource(string? DisplayName, string? State, Dictionary<string, JsonElement>? Properties);

    private static partial class RestartLog
    {
        [LoggerMessage(2530, LogLevel.Warning, "Forced restart of the Operations Agent requested: killing process {ProcessId} ({Target}) without a shutdown, then starting the resource through the AppHost. CorrelationId: {CorrelationId}")]
        public static partial void ForcedRestartRequested(ILogger logger, int processId, string target, string correlationId);

        [LoggerMessage(2531, LogLevel.Information, "Operations Agent restarted: process {KilledProcessId} was killed, the AppHost started process {StartedProcessId}. CorrelationId: {CorrelationId}")]
        public static partial void Restarted(ILogger logger, int killedProcessId, int startedProcessId, string correlationId);

        [LoggerMessage(2532, LogLevel.Warning, "Operations Agent kill and restart stopped: {Reason} CorrelationId: {CorrelationId}")]
        public static partial void RestartFailed(ILogger logger, string reason, string correlationId);
    }
}
