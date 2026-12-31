using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services.Points;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace Hafiz.Web.Helpers;

/// <summary>
/// Standardized Server-Sent Events (SSE) writer following the MDN EventSource specification:
/// disables response buffering, emits reconnect directive + initial connected event, sends periodic
/// keep-alive comments, and tears down cleanly on client abort or access revocation.
/// </summary>
public static class SseStreamHelper
{
    private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(20);

    public static async Task StreamAsync(
        HttpContext httpContext,
        IAsyncEnumerable<PointsRealtimeEvent> stream,
        Func<PointsRealtimeEvent, bool>? predicate = null,
        Func<PointsRealtimeEvent, CancellationToken, Task<bool>>? verifyStillAllowed = null,
        CancellationToken cancellationToken = default
    )
    {
        httpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();

        var response = httpContext.Response;
        response.StatusCode = StatusCodes.Status200OK;
        response.Headers.ContentType = "text/event-stream; charset=utf-8";
        response.Headers.CacheControl = "no-cache, no-store, must-revalidate";
        response.Headers["Pragma"] = "no-cache";
        response.Headers["X-Accel-Buffering"] = "no";

        await response.WriteAsync("retry: 3000\n", cancellationToken);
        await response.WriteAsync("event: connected\ndata: {\"ok\":true}\n\n", cancellationToken);
        await response.Body.FlushAsync(cancellationToken);

        await using var enumerator = stream.GetAsyncEnumerator(cancellationToken);
        var moveNextTask = enumerator.MoveNextAsync().AsTask();

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var heartbeatTask = Task.Delay(HeartbeatInterval, cancellationToken);
                var completed = await Task.WhenAny(moveNextTask, heartbeatTask);

                if (completed == heartbeatTask)
                {
                    await response.WriteAsync(": keep-alive\n\n", cancellationToken);
                    await response.Body.FlushAsync(cancellationToken);
                    continue;
                }

                if (!await moveNextTask)
                    break;

                var evt = enumerator.Current;

                if (verifyStillAllowed != null)
                {
                    bool allowed = await verifyStillAllowed(evt, cancellationToken);
                    if (!allowed)
                    {
                        await response.WriteAsync(
                            "event: revoked\ndata: {\"revoked\":true}\n\n",
                            cancellationToken
                        );
                        await response.Body.FlushAsync(cancellationToken);
                        break;
                    }
                }

                if (predicate == null || predicate(evt))
                {
                    var payload = JsonSerializer.Serialize(
                        new
                        {
                            type = evt.EventType.ToString(),
                            ts = evt.TimestampUtc.ToString("O"),
                        }
                    );
                    await response.WriteAsync(
                        $"event: update\ndata: {payload}\n\n",
                        cancellationToken
                    );
                    await response.Body.FlushAsync(cancellationToken);
                }

                moveNextTask = enumerator.MoveNextAsync().AsTask();
            }
        }
        catch (OperationCanceledException)
        {
            // Normal client disconnect / tab close
        }
    }
}
