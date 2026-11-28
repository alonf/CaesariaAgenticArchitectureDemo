using System.Text.Json;

namespace DemoControl.Web.Services;

internal sealed class WorkflowDefinitionApiClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions SerializerOptions = CaesareaJsonDefaults.CreateSerializerOptions();

    public async Task<WorkflowDefinitionState> GetStatusAsync(CancellationToken cancellationToken)
    {
        var correlationId = CorrelationIds.Create();
        using var request = CreateRequest("/api/operations-agent/workflow-definition/", correlationId);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        await response.EnsureSuccessAsync(cancellationToken);

        return await response.Content.ReadFromJsonAsync<WorkflowDefinitionState>(SerializerOptions, cancellationToken)
            ?? throw new InvalidOperationException("Workflow definition response was empty.");
    }

    public async Task<WorkflowDefinitionState> SetModeAsync(string mode, CancellationToken cancellationToken)
    {
        var correlationId = CorrelationIds.Create();
        using var request = CreateRequest("/api/operations-agent/workflow-definition/", correlationId);
        request.Method = HttpMethod.Post;
        request.Content = JsonContent.Create(new WorkflowDefinitionState(mode), options: SerializerOptions);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        await response.EnsureSuccessAsync(cancellationToken);

        return await response.Content.ReadFromJsonAsync<WorkflowDefinitionState>(SerializerOptions, cancellationToken)
            ?? throw new InvalidOperationException("Workflow definition response was empty.");
    }

    private static HttpRequestMessage CreateRequest(string relativeUri, string correlationId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, relativeUri);
        request.Headers.Add(CorrelationHeaderNames.XCorrelationId, correlationId);
        return request;
    }
}

internal sealed record WorkflowDefinitionState(string Mode);
