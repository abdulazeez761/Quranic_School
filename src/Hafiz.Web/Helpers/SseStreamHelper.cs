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
/// keep-alive comments on a synchronized timer, and tears down cleanly on client abort or revocation
/// without ever disposing an in-flight async iterator.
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

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var ct = linkedCts.Token;
        using var writeLock = new SemaphoreSlim(1, 1);

        async Task WriteFrameAsync(string frame, CancellationToken token)
        {
            await writeLock.WaitAsync(token);
            try
            {
                await response.WriteAsync(frame, token);
                await response.Body.FlushAsync(token);
            }
            finally
            {
                writeLock.Release();
            }
        }

        try
        {
            await WriteFrameAsync("retry: 3000\nevent: connected\ndata: {\"ok\":true}\n\n", ct);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        // Dedicated keep-alive heartbeat loop synchronized via writeLock so await foreach owns enumerator lifecycle cleanly
        var heartbeatTask = Task.Run(
            async () =>
            {
                using var timer = new PeriodicTimer(HeartbeatInterval);
                try
                {
                    while (await timer.WaitForNextTickAsync(ct))
                    {
                        await WriteFrameAsync(": keep-alive\n\n", ct);
                    }
                }
                catch (OperationCanceledException)
                {
                    // Normal shutdown
                }
                catch (ObjectDisposedException)
                {
                    // Connection already closed
                }
            },
            CancellationToken.None
        );

        try
        {
            await foreach (var evt in stream.WithCancellation(ct))
            {
                if (verifyStillAllowed != null)
                {
                    bool allowed = await verifyStillAllowed(evt, ct);
                    if (!allowed)
                    {
                        await WriteFrameAsync(
                            "event: revoked\ndata: {\"revoked\":true}\n\n",
                            ct
                        );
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
                    await WriteFrameAsync($"event: update\ndata: {payload}\n\n", ct);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Normal client disconnect / tab close
        }
        finally
        {
            linkedCts.Cancel();
            try
            {
                await heartbeatTask;
            }
            catch (OperationCanceledException)
            {
                // Ignore cancellation during cleanup
            }
        }
    }
}
