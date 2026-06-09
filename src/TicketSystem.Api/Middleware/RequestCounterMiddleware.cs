using TicketSystem.Application.Common.Interfaces;

namespace TicketSystem.Api.Middleware;

/// <summary>
/// Counts inbound API requests in Redis so the figure is shared across all API instances.
/// </summary>
public class RequestCounterMiddleware
{
    private readonly RequestDelegate _next;

    public RequestCounterMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, IRequestCounter counter)
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            try { await counter.IncrementAsync(context.RequestAborted); }
            catch { /* never fail a request because of metrics */ }
        }

        await _next(context);
    }
}
