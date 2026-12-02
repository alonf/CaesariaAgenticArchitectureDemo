using System.Globalization;

namespace CommandCenter.Web.Services;

/// <summary>
/// What the run panel says about a run the Operations Agent no longer knows. It claims only what
/// the facts support: a restart only when the service started after the run did, and "nothing was
/// executed" only when the run's last report shows it parked at its gate with no execute step and
/// no command. Anything else is said to be unknown, and the operator is sent to the Energy Hub.
/// </summary>
internal static class LostWorkflowRun
{
    /// <summary>
    /// Describes a run the Operations Agent no longer knows.
    /// </summary>
    /// <param name="lost">The run's last report.</param>
    /// <param name="serviceStartedAt">When the Operations Agent now answering started, if known.</param>
    /// <param name="zone">The time zone the restart time is shown in; local when omitted.</param>
    /// <returns>The panel's message.</returns>
    public static string Describe(OperationsAgentWorkflowRunReport lost, DateTimeOffset? serviceStartedAt, TimeZoneInfo? zone = null)
    {
        ArgumentNullException.ThrowIfNull(lost);

        var runId = lost.RunId.Length > 8 ? lost.RunId[..8] : lost.RunId;
        var runStartedAt = lost.Steps.Count > 0 ? lost.Steps.Min(step => step.At) : (DateTimeOffset?)null;

        if (serviceStartedAt is not { } started
            || (runStartedAt is { } runStart && started <= runStart)
            || lost.Durability != OperationsAgentWorkflowDurabilityMode.InMemory)
        {
            return $"The Operations Agent no longer knows run {runId}.";
        }

        var at = TimeZoneInfo.ConvertTime(started, zone ?? TimeZoneInfo.Local).ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        var parkedAtGate = !lost.CommandExecuted
            && lost.Steps.Any(step => step is { ExecutorId: "approval", Status: "Waiting" })
            && lost.Steps.All(step => step.ExecutorId != "execute");

        return parkedAtGate
            ? $"Run {runId} did not survive the restart (durability: In memory). The Operations Agent restarted at {at}; the run existed only in its memory and was waiting for approval, so the approval is gone and nothing was executed."
            : $"Run {runId} did not survive the restart (durability: In memory). The Operations Agent restarted at {at} while the run was not parked at its approval gate, so what it did is unknown: a command may have reached the Energy Hub. Check {lost.AssetId} there.";
    }
}
