using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services.Points;

namespace Hafiz.Infrastructure.Services;

/// <summary>
/// Thread-safe, tenant-isolated in-memory pub/sub hub backing Server-Sent Events (SSE).
/// Uses bounded channels per client connection with DropOldest backpressure so slow or
/// disconnected clients never block publishers or leak memory.
/// </summary>
public sealed class InMemoryPointsRealtimeHub : IPointsRealtimeNotifier, IPointsRealtimeStream
{
    private const int PerClientChannelCapacity = 32;

    private readonly ConcurrentDictionary<
        Guid,
        ConcurrentDictionary<Guid, Channel<PointsRealtimeEvent>>
    > _instituteSubscribers = new();

    public Task PublishInstituteUpdateAsync(
        Guid instituteId,
        PointsRealtimeEvent evt,
        CancellationToken ct = default
    )
    {
        if (instituteId == Guid.Empty)
            return Task.CompletedTask;

        if (!_instituteSubscribers.TryGetValue(instituteId, out var subscribers) || subscribers.IsEmpty)
            return Task.CompletedTask;

        var normalized = evt.OccurredAtUtc.HasValue
            ? evt
            : evt with { OccurredAtUtc = DateTime.UtcNow };

        foreach (var kvp in subscribers)
        {
            kvp.Value.Writer.TryWrite(normalized);
        }

        return Task.CompletedTask;
    }

    public async IAsyncEnumerable<PointsRealtimeEvent> SubscribeInstituteAsync(
        Guid instituteId,
        [EnumeratorCancellation] CancellationToken ct
    )
    {
        if (instituteId == Guid.Empty)
            yield break;

        var subscriberId = Guid.NewGuid();
        var channel = Channel.CreateBounded<PointsRealtimeEvent>(
            new BoundedChannelOptions(PerClientChannelCapacity)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = false,
            }
        );

        var bucket = _instituteSubscribers.GetOrAdd(
            instituteId,
            _ => new ConcurrentDictionary<Guid, Channel<PointsRealtimeEvent>>()
        );
        bucket[subscriberId] = channel;

        try
        {
            await foreach (var item in channel.Reader.ReadAllAsync(ct))
            {
                yield return item;
            }
        }
        finally
        {
            channel.Writer.TryComplete();
            if (_instituteSubscribers.TryGetValue(instituteId, out var currentBucket))
            {
                currentBucket.TryRemove(subscriberId, out _);
                if (currentBucket.IsEmpty)
                {
                    _instituteSubscribers.TryRemove(
                        new KeyValuePair<Guid, ConcurrentDictionary<Guid, Channel<PointsRealtimeEvent>>>(
                            instituteId,
                            currentBucket
                        )
                    );
                }
            }
        }
    }

    /// <summary>
    /// Diagnostic helper used in automated tests to verify clean subscription lifecycle & disposal.
    /// </summary>
    public int GetActiveSubscriberCount(Guid instituteId) =>
        _instituteSubscribers.TryGetValue(instituteId, out var bucket) ? bucket.Count : 0;
}
