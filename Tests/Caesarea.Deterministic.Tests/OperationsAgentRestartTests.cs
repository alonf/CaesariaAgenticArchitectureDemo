using System.Text.Json;
using DemoControl.Web.Services;

namespace Caesarea.Deterministic.Tests;

/// <summary>
/// The Workflow beat's crash control, with the Aspire CLI and the process table faked: it kills
/// only the process that runs the resource's own project, never hangs on the CLI, always releases
/// itself, and says plainly when the service is left down.
/// </summary>
public sealed class OperationsAgentRestartTests : IDisposable
{
    private static readonly string Assembly = Path.Combine(Path.GetTempPath(), "caesarea-restart", "OperationsAgent.Api.dll");
    private static readonly string OwnExecutable = Path.ChangeExtension(Assembly, OperatingSystem.IsWindows() ? ".exe" : null);
    private readonly string _appHost = Path.Combine(Path.GetTempPath(), $"caesarea-apphost-{Guid.NewGuid():N}.csproj");

    public OperationsAgentRestartTests() => File.WriteAllText(_appHost, "<Project />");

    public void Dispose() => File.Delete(_appHost);

    [Fact]
    public async Task KillsTheResourcesOwnProcessAndWaitsUntilTheAppHostStartedANewOne()
    {
        var (restart, cli, processes) = Create();

        Assert.True(await restart.KillAndRestartAsync(TestContext.Current.CancellationToken));

        Assert.True(processes.Killed);
        Assert.Equal(1, cli.Starts);
        Assert.StartsWith("Restarted: process 100 was killed", restart.Message, StringComparison.Ordinal);
        Assert.False(restart.Error);
        Assert.False(restart.Busy);
    }

    [Fact]
    public async Task AProcessThatDoesNotRunTheResourcesOwnProjectIsNeverKilled()
    {
        // The AppHost reports a dotnet host: the host executable alone proves nothing.
        var (restart, cli, processes) = Create(commandLine: "\"C:\\Program Files\\dotnet\\dotnet.exe\" C:\\elsewhere\\Other.dll", executable: "C:\\Program Files\\dotnet\\dotnet.exe");

        Assert.False(await restart.KillAndRestartAsync(TestContext.Current.CancellationToken));

        Assert.False(processes.Killed);
        Assert.Equal(0, cli.Starts);
        Assert.Contains("does not run the resource's own project (OperationsAgent.Api.dll); nothing was killed", restart.Message, StringComparison.Ordinal);
        Assert.True(restart.Error);
        Assert.False(restart.Busy);
    }

    [Fact]
    public async Task AProcessWhoseCommandLineCannotBeConfirmedIsNeverKilled()
    {
        var (restart, _, processes) = Create(confirmable: false);

        Assert.False(await restart.KillAndRestartAsync(TestContext.Current.CancellationToken));

        Assert.False(processes.Killed);
        Assert.Contains("no command line that can be confirmed", restart.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheResourcesProjectIsMatchedUnderADotnetHostOrAsItsOwnExecutable()
    {
        var hosted = new OperationsAgentRestart.AspireResource("Running", 1, "C:\\Program Files\\dotnet\\dotnet.exe", Assembly);
        var own = new OperationsAgentRestart.AspireResource("Running", 1, OwnExecutable, Assembly);
        var noTarget = new OperationsAgentRestart.AspireResource("Running", 1, OwnExecutable, null);

        Assert.Null(OperationsAgentRestart.Mismatch(new FakeProcess($"dotnet \"{Assembly}\""), hosted));
        Assert.Null(OperationsAgentRestart.Mismatch(new FakeProcess($"\"{OwnExecutable}\""), own));
        Assert.NotNull(OperationsAgentRestart.Mismatch(new FakeProcess("\"C:\\Program Files\\dotnet\\dotnet.exe\" exec other.dll"), hosted));
        Assert.NotNull(OperationsAgentRestart.Mismatch(new FakeProcess($"\"{OwnExecutable}\""), noTarget));
    }

    [Fact]
    public async Task AFailedStartAfterTheKillSaysTheServiceIsDownAndHowToStartIt()
    {
        var (restart, _, processes) = Create(start: StartBehaviour.Fail);

        Assert.False(await restart.KillAndRestartAsync(TestContext.Current.CancellationToken));

        Assert.True(processes.Killed);
        Assert.StartsWith("The Operations Agent was killed and is DOWN:", restart.Message, StringComparison.Ordinal);
        Assert.Contains("aspire resource operationsagent-api start --apphost", restart.Message, StringComparison.Ordinal);
        Assert.True(restart.Error);
        Assert.False(restart.Busy);

        // The control released itself: the next press runs, and finds nothing to kill.
        Assert.False(await restart.KillAndRestartAsync(TestContext.Current.CancellationToken));
        Assert.Contains("not running; nothing was killed", restart.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ACliThatTimesOutStopsTheSequenceWithoutHanging()
    {
        var (restart, _, processes) = Create(start: StartBehaviour.TimeOut);

        Assert.False(await restart.KillAndRestartAsync(TestContext.Current.CancellationToken));

        Assert.True(processes.Killed);
        Assert.Contains("did not finish within", restart.Message, StringComparison.Ordinal);
        Assert.Contains("is DOWN", restart.Message, StringComparison.Ordinal);
        Assert.False(restart.Busy);
    }

    [Fact]
    public async Task ADescribeThatTimesOutKillsNothing()
    {
        var (restart, cli, processes) = Create();
        cli.DescribeTimesOut = true;

        Assert.False(await restart.KillAndRestartAsync(TestContext.Current.CancellationToken));

        Assert.False(processes.Killed);
        Assert.StartsWith("Kill and restart stopped:", restart.Message, StringComparison.Ordinal);
        Assert.False(restart.Busy);
    }

    [Fact]
    public async Task TheControlIsOffOutsideDevelopment()
    {
        using var restart = new OperationsAgentRestart(
            new OperationsAgentRestartSettings(isDevelopment: false, _appHost, "aspire"),
            new FakeCli(), new FakeProcesses(null), new FakeHttpClientFactory(), TimeProvider.System, NullLogger<OperationsAgentRestart>.Instance);

        Assert.Equal("Available only in local Development.", restart.DisabledReason);
        Assert.False(await restart.KillAndRestartAsync(TestContext.Current.CancellationToken));
    }

    private (OperationsAgentRestart Restart, FakeCli Cli, FakeProcesses Processes) Create(
        string? commandLine = null, string? executable = null, StartBehaviour start = StartBehaviour.Start, bool confirmable = true)
    {
        var cli = new FakeCli { Executable = executable ?? OwnExecutable, Start = start };
        var processes = new FakeProcesses(confirmable ? commandLine ?? $"\"{OwnExecutable}\"" : null) { OnKill = cli.ProcessDied };
        var restart = new OperationsAgentRestart(
            new OperationsAgentRestartSettings(isDevelopment: true, _appHost, "aspire"),
            cli, processes, new FakeHttpClientFactory(), TimeProvider.System, NullLogger<OperationsAgentRestart>.Instance);
        return (restart, cli, processes);
    }

    private enum StartBehaviour
    {
        Start,
        Fail,
        TimeOut
    }

    // The AppHost as the CLI reports it: one resource, killed and started through the fakes.
    private sealed class FakeCli : IAspireCli
    {
        private string _state = "Running";
        private int? _processId = 100;

        public string Executable { get; init; } = string.Empty;

        public StartBehaviour Start { get; init; }

        public bool DescribeTimesOut { get; set; }

        public int Starts { get; private set; }

        public void ProcessDied() => (_state, _processId) = ("Exited", null);

        public Task<string> RunAsync(IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancellationToken)
        {
            if (arguments[0] == "describe")
            {
                return DescribeTimesOut
                    ? Task.FromException<string>(new TimeoutException($"aspire describe did not finish within {timeout.TotalSeconds:0} seconds and was stopped."))
                    : Task.FromResult("Scanning for running AppHosts...\n" + JsonSerializer.Serialize(new
                    {
                        resources = new[]
                        {
                            new
                            {
                                displayName = "operationsagent-api",
                                state = _state,
                                properties = new Dictionary<string, object?>
                                {
                                    ["executable.pid"] = _processId,
                                    ["executable.path"] = Executable,
                                    ["project.targetPath"] = Assembly
                                }
                            }
                        }
                    }));
            }

            Starts++;

            switch (Start)
            {
                case StartBehaviour.Fail:
                    return Task.FromException<string>(new InvalidOperationException("aspire resource failed with exit code 1: resource not found"));
                case StartBehaviour.TimeOut:
                    return Task.FromException<string>(new TimeoutException($"aspire resource did not finish within {timeout.TotalSeconds:0} seconds and was stopped."));
                default:
                    (_state, _processId) = ("Running", 200);
                    return Task.FromResult("started");
            }
        }
    }

    private sealed class FakeProcesses(string? commandLine) : IResourceProcesses
    {
        public bool Killed { get; private set; }

        public Action? OnKill { get; init; }

        public string? UnavailableReason => null;

        public IResourceProcess? Open(int processId) =>
            processId == 100 && !Killed ? new FakeProcess(commandLine, () => { Killed = true; OnKill?.Invoke(); }) : null;
    }

    private sealed class FakeProcess(string? commandLine, Action? kill = null) : IResourceProcess
    {
        public int Id => 100;

        public DateTimeOffset StartTime { get; } = DateTimeOffset.UtcNow;

        public string? CommandLine => commandLine;

        public void Kill() => kill?.Invoke();

        public Task WaitForExitAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public void Dispose()
        {
        }
    }
}
