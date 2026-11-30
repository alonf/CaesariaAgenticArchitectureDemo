using System.Text.Json;

namespace DemoControl.Web.Services;

/// <summary>
/// Reads and sets where new remediation runs keep their state: in memory, or checkpointed.
/// </summary>
internal sealed class WorkflowDurabilityApiClient(HttpClient httpClient)
{
    private const string Route = "/api/operations-agent/workflow-durability/";
    private static readonly JsonSerializerOptions SerializerOptions = CaesareaJsonDefaults.CreateSerializerOptions();

    public async Task<WorkflowDurabilityState> GetStatusAsync(CancellationToken cancellationToken)
    {
        using var request = CreateRequest(HttpMethod.Get);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        await response.EnsureSuccessAsync(cancellationToken);

        return await response.Content.ReadFromJsonAsync<WorkflowDurabilityState>(SerializerOptions, cancellationToken)
            ?? throw new InvalidOperationException("Workflow durability response was empty.");
    }

    public async Task<WorkflowDurabilityState> SetModeAsync(string mode, CancellationToken cancellationToken)
    {
        using var request = CreateRequest(HttpMethod.Post);
        request.Content = JsonContent.Create(new WorkflowDurabilityState(mode), options: SerializerOptions);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        await response.EnsureSuccessAsync(cancellationToken);

        return await response.Content.ReadFromJsonAsync<WorkflowDurabilityState>(SerializerOptions, cancellationToken)
            ?? throw new InvalidOperationException("Workflow durability response was empty.");
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method)
    {
        var request = new HttpRequestMessage(method, Route);
        request.Headers.Add(CorrelationHeaderNames.XCorrelationId, CorrelationIds.Create());
        return request;
    }
}

internal sealed record WorkflowDurabilityState(string Mode);
