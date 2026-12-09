namespace FinanceProcessor.Web.Handlers;

/// <summary>
/// Gives every call to the API a correlation id, sent in the <c>x-correlation-id</c> header, and adds it to the logs
/// written while the call runs. The API stores the same id with the upload and sends it to the worker, so a screen
/// action can be followed through the whole system. Every attempt of a call carries the same id.
/// </summary>
public sealed class CorrelationIdHandler(ILogger<CorrelationIdHandler> logger) : DelegatingHandler
{
    public const string HeaderName = "x-correlation-id";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (!request.Headers.Contains(HeaderName))
            request.Headers.Add(HeaderName, Guid.NewGuid().ToString("N"));

        var correlationId = request.Headers.GetValues(HeaderName).First();

        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            return await base.SendAsync(request, cancellationToken);
        }
    }
}
