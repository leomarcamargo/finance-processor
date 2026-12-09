using FinanceProcessor.Infrastructure.Core.Correlation;

namespace FinanceProcessor.API.Middlewares;

/// <summary>
/// Gives every request a correlation id: the one sent by the caller in the <c>x-correlation-id</c> header, or a new
/// one. The id is returned in the response, kept in the <see cref="ICorrelationContext"/> (so it is stored with the
/// upload and sent with the import request), and added to every log written while the request is handled.
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next,
    ILogger<CorrelationIdMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context,
        ICorrelationContext correlationContext)
    {
        var correlationId = context.Request.Headers[CorrelationId.HeaderName].FirstOrDefault();
        if (!CorrelationId.IsValid(correlationId))
            correlationId = CorrelationId.New();

        correlationContext.CorrelationId = correlationId;

        // The exception handler clears the response headers, so the id is set when the response starts.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationId.HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId! }))
        {
            await next(context);
        }
    }
}
