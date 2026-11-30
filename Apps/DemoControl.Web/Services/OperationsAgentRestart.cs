using System.Diagnostics;
using System.Globalization;
using System.Management;
using System.Runtime.Versioning;
using System.Text.Json;

namespace DemoControl.Web.Services;

/// <summary>
/// Where the Director finds the Aspire AppHost that owns the Operations Agent. The AppHost tells
/// the Director its own project path; without it the stack is not running under Aspire, and there
/// is no orchestrator to start the service again after it is killed.
/// </summary>
internal sealed class OperationsAgentRestartSettings(IHostEnvironment environment)
{
    /// <summary>The variable the AppHost sets on the Director to its own project file.</summary>
    public const string AppHostProjectVariable = "CAESAREA_APPHOST_PROJECT";

    /// <summary>The AppHost resource the control restarts - and the only one it touches.</summary>
    public const string ResourceName = "operationsagent-api";

    public string? AppHostProject { get; } = Environment.GetEnvironmentVariable(AppHostProjectVariable);

    public string? AspireCli { get; } = FindAspireCli();

    /// <summary>Gets why the control is unavailable, or <see langword="null"/> when it can run.</summary>
    public string? DisabledReason
    {
        get
        {
            if (!environment.IsDevelopment())
            {
                return "Available only in local Development.";
            }

            if (!OperatingSystem.IsWindows())
            {
                return "Available on Windows only: the process is resolved from its Win32_Process command line.";
            }

            if (AppHostProject is not { } project || !File.Exists(project))
            {
                return "The stack is not running under the Aspire AppHost, so nothing could start the Operations Agent again after a kill. Start it with the AppHost.";
            }

            return AspireCli is null ? "The Aspire CLI was found neither on PATH nor in the NuGet cache." : null;
        }
    }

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
/// The Workflow beat's crash control: force-terminates the Operations Agent - no graceful
/// shutdown, so nothing in the service gets to tidy up - and asks the Aspire AppHost to start the
/// same resource again. The process is the one the AppHost reports for that resource, and it is
/// killed only after its own command line is confirmed to run that resource's executable. Service
/// discovery is untouched: the AppHost keeps the resource's endpoints and proxies them to the new
/// process.
/// </summary>
internal sealed partial class OperationsAgentRestart(
    OperationsAgentRestartSettings settings,
    IHttpClientFactory httpClients,
    TimeProvider timeProvider,
    ILogger<OperationsAgentRestart> logger) : IDisposable
{
    /// <summary>The named client that probes the restarted service's health endpoint.</summary>
    public const string HealthClientName = "operationsagent-restart-health";

    private static readonly JsonSerializerOptions DescribeJson = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile string? _message;

    /// <summary>Gets why the control is unavailable, or <see langword="null"/> when it can run.</summary>
    public string? DisabledReason => settings.DisabledReason;

    public bool Busy { get; private set; }

    public bool Error { get; private set; }

    public string? Message => _message;

    /// <summary>Raised whenever the status line changes, so an open page can redraw it.</summary>
    public event Action? Changed;

    /// <summary>
    /// Kills the Operations Agent process and starts it again through the AppHost. Every step is
    /// reported on the status line; a failure stops the sequence and says where.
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
        Busy = true;

        try
        {
            Report("Resolving the Operations Agent process from the AppHost...");
            var before = await DescribeAsync(cancellationToken);

            if (before is not { State: "Running", ProcessId: { } processId })
            {
                throw new InvalidOperationException($"The AppHost reports the Operations Agent as {before?.State ?? "missing"}, not running; nothing was killed.");
            }

            var commandLine = ReadCommandLine(processId)
                ?? throw new InvalidOperationException($"Process {processId} is no longer running; nothing was killed.");

            if (!RunsResource(commandLine, before))
            {
                throw new InvalidOperationException($"Process {processId}'s command line does not run {before.ExecutablePath}; nothing was killed.");
            }

            RestartLog.ForcedRestartRequested(logger, processId, before.ExecutablePath ?? "unknown", correlationId);

            using (var process = Process.GetProcessById(processId))
            {
                // A forced termination: the service gets no shutdown, exactly like a crash.
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(cancellationToken);
            }

            var killedAt = timeProvider.GetLocalNow();
            Report($"Killed process {processId} at {killedAt:HH:mm:ss} (forced, no shutdown). Waiting for the AppHost to see it exit...");
            await WaitForAsync(resource => resource.State is not "Running" || resource.ProcessId != processId, TimeSpan.FromSeconds(30), cancellationToken);

            Report("Starting the Operations Agent again through the AppHost (aspire resource start)...");
            await RunCliAsync(["resource", OperationsAgentRestartSettings.ResourceName, "start"], cancellationToken);
            var after = await WaitForAsync(resource => resource is { State: "Running", ProcessId: { } started } && started != processId, TimeSpan.FromSeconds(90), cancellationToken);

            await WaitForHealthAsync(cancellationToken);
            RestartLog.Restarted(logger, processId, after.ProcessId ?? 0, correlationId);
            Report($"Restarted: process {processId} was killed at {killedAt:HH:mm:ss}; the AppHost started process {after.ProcessId} at {timeProvider.GetLocalNow():HH:mm:ss}, on the same addresses.");
            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or TimeoutException or IOException
            or System.ComponentModel.Win32Exception or JsonException or ManagementException or HttpRequestException)
        {
            RestartLog.RestartFailed(logger, exception.Message, correlationId);
            Report($"Kill and restart stopped: {exception.Message}", error: true);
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

    // The executable the AppHost launched, or the assembly a `dotnet` host runs: either way the
    // command line names it, which is how this control tells the resource from any other process.
    private static bool RunsResource(string commandLine, AspireResource resource) =>
        (resource.ExecutablePath is { Length: > 0 } executable && commandLine.Contains(executable, StringComparison.OrdinalIgnoreCase))
        || (resource.TargetPath is { Length: > 0 } assembly && commandLine.Contains(assembly, StringComparison.OrdinalIgnoreCase));

    private static string? ReadCommandLine(int processId)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        return ReadWindowsCommandLine(processId);
    }

    [SupportedOSPlatform("windows")]
    private static string? ReadWindowsCommandLine(int processId)
    {
        using var searcher = new ManagementObjectSearcher(
            $"SELECT CommandLine FROM Win32_Process WHERE ProcessId = {processId.ToString(CultureInfo.InvariantCulture)}");
        using var results = searcher.Get();
        using var result = results.Cast<ManagementBaseObject>().FirstOrDefault();

        return result?["CommandLine"] as string;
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
        var output = await RunCliAsync(["describe", OperationsAgentRestartSettings.ResourceName, "--format", "json"], cancellationToken);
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
        return new AspireResource(resource.State ?? "Unknown", processId, Property(resource, "executable.path"), Property(resource, "project.targetPath"));
    }

    private static string? Property(AspireDescribedResource resource, string name) =>
        resource.Properties?.TryGetValue(name, out var value) == true && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private async Task<string> RunCliAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(settings.AspireCli!)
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

        using var process = Process.Start(start) ?? throw new InvalidOperationException("The Aspire CLI could not be started.");
        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        await Task.WhenAll(output, error);

        return process.ExitCode == 0
            ? await output
            : throw new InvalidOperationException($"aspire {arguments[0]} failed with exit code {process.ExitCode}: {(await error).Trim()} {(await output).Trim()}".Trim());
    }

    private sealed record AspireResource(string State, int? ProcessId, string? ExecutablePath, string? TargetPath);

    private sealed record AspireDescription(IReadOnlyList<AspireDescribedResource>? Resources);

    private sealed record AspireDescribedResource(string? DisplayName, string? State, Dictionary<string, JsonElement>? Properties);

    private static partial class RestartLog
    {
        [LoggerMessage(2530, LogLevel.Warning, "Forced restart of the Operations Agent requested: killing process {ProcessId} ({ExecutablePath}) without a shutdown, then starting the resource through the AppHost. CorrelationId: {CorrelationId}")]
        public static partial void ForcedRestartRequested(ILogger logger, int processId, string executablePath, string correlationId);

        [LoggerMessage(2531, LogLevel.Information, "Operations Agent restarted: process {KilledProcessId} was killed, the AppHost started process {StartedProcessId}. CorrelationId: {CorrelationId}")]
        public static partial void Restarted(ILogger logger, int killedProcessId, int startedProcessId, string correlationId);

        [LoggerMessage(2532, LogLevel.Warning, "Operations Agent kill and restart stopped: {Reason} CorrelationId: {CorrelationId}")]
        public static partial void RestartFailed(ILogger logger, string reason, string correlationId);
    }
}
