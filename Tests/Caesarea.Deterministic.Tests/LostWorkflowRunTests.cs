using CommandCenter.Web.Services;
using OperationsAgent.Contracts;

namespace Caesarea.Deterministic.Tests;

/// <summary>
/// What the run panel says about a run the Operations Agent no longer knows: a restart only
/// when the facts show one, and "nothing was executed" only for a run parked at its gate.
/// </summary>
public sealed class LostWorkflowRunTests
{
    [Fact]
    public void LostRunTextClaimsNothingExecutedOnlyForARunParkedAtItsGate()
    {
        var started = DateTimeOffset.UtcNow;
        var restartedAt = started.AddMinutes(1);
        OperationsAgentWorkflowStep[] parked =
        [
            new("validate", "Completed", started, null), new("policy", "Completed", started, null), new("approval", "Waiting", started, null)
        ];
        OperationsAgentWorkflowStep[] executing =
        [
            .. parked[..2], new("approval", "Completed", started, null), new("execute", "Running", started, null)
        ];

        var lostAtGate = LostWorkflowRun.Describe(Report(parked), restartedAt, TimeZoneInfo.Utc);
        Assert.StartsWith("Run 0123abcd did not survive the restart (durability: In memory).", lostAtGate, StringComparison.Ordinal);
        Assert.Contains("nothing was executed", lostAtGate, StringComparison.Ordinal);
        Assert.Contains(restartedAt.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture), lostAtGate, StringComparison.Ordinal);

        // Past the gate, or a command already recorded: unknown, and the operator is sent to the Hub.
        foreach (var unknown in new[] { Report(executing), Report(parked, commandExecuted: true), Report(parked[..1]) })
        {
            var text = LostWorkflowRun.Describe(unknown, restartedAt, TimeZoneInfo.Utc);
            Assert.Contains("what it did is unknown", text, StringComparison.Ordinal);
            Assert.Contains("Check L-417 there", text, StringComparison.Ordinal);
            Assert.DoesNotContain("nothing was executed", text, StringComparison.Ordinal);
        }

        // No restart established, or a checkpointed run: no claim at all.
        Assert.Equal("The Operations Agent no longer knows run 0123abcd.", LostWorkflowRun.Describe(Report(parked), started.AddMinutes(-1)));
        Assert.Equal("The Operations Agent no longer knows run 0123abcd.", LostWorkflowRun.Describe(Report(parked), null));
        Assert.Equal("The Operations Agent no longer knows run 0123abcd.",
            LostWorkflowRun.Describe(Report(parked) with { Durability = OperationsAgentWorkflowDurabilityMode.Checkpointed }, restartedAt));
    }

    private static OperationsAgentWorkflowRunReport Report(IReadOnlyList<OperationsAgentWorkflowStep> steps, bool commandExecuted = false) =>
        new("0123abcd0123abcd0123abcd0123abcd", "L-417", "corr", false, commandExecuted, false, "Running", "The workflow is running.", null, steps);
}
