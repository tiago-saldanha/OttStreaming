using System.Diagnostics;

namespace OttStreaming.Server.Middlewares;

public sealed class StreamingLoggingMiddleware
{
    private readonly RequestDelegate _next;

    public StreamingLoggingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/hls"))
        {
            await _next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        var timestamp = DateTime.Now;

        await _next(context);

        stopwatch.Stop();

        Console.WriteLine(
            $"[{timestamp:HH:mm:ss.fff}] " +
            $"Connection: {context.Connection.Id} | " +
            $"{context.Request.Method} " +
            $"{context.Request.Path} | " +
            $"Range: {context.Request.Headers.Range} | " +
            $"Status: {context.Response.StatusCode} | " +
            $"Size: {context.Response.ContentLength} bytes | " +
            $"Elapsed: {stopwatch.Elapsed.TotalMilliseconds:F2} ms"
        );
    }
}