using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Middleware;

public class MetricsMiddleware
{
    private readonly RequestDelegate _next;
    private static readonly Stopwatch Uptime = Stopwatch.StartNew();
    private static long _requestCount;
    private static long _errorCount;

    public MetricsMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        Interlocked.Increment(ref _requestCount);

        try
        {
            await _next(context);
        }
        catch
        {
            Interlocked.Increment(ref _errorCount);
            throw;
        }
    }

    public static void MapMetricsEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/metrics", async (HttpContext context) =>
        {
            var metrics = new
            {
                uptime_seconds = (int)Uptime.Elapsed.TotalSeconds,
                total_requests = Interlocked.Read(ref _requestCount),
                total_errors = Interlocked.Read(ref _errorCount),
                error_rate = Interlocked.Read(ref _requestCount) > 0
                    ? Math.Round((double)Interlocked.Read(ref _errorCount) / Interlocked.Read(ref _requestCount) * 100, 2)
                    : 0,
                timestamp = DateTime.UtcNow,
                version = "0.7.0"
            };

            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(metrics, new JsonSerializerOptions { WriteIndented = true }));
        });
    }
}
