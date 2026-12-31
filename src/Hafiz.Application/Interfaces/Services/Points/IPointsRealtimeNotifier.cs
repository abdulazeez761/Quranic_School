using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Hafiz.Application.Interfaces.Services.Points;

public enum PointsRealtimeEventType
{
    PointsChanged = 1,
    SeasonChanged = 2,
    RedemptionChanged = 3,
    RewardChanged = 4,
    RulesChanged = 5,
    SettingsChanged = 6,
}

/// <summary>
/// Lightweight, PII-free change notification signal broadcast per institute.
/// Clients react to signals by fetching their authorized, role-appropriate snapshot.
/// </summary>
public sealed record PointsRealtimeEvent(
    PointsRealtimeEventType EventType,
    Guid? StudentId = null,
    DateTime? OccurredAtUtc = null
)
{
    public DateTime TimestampUtc => OccurredAtUtc ?? DateTime.UtcNow;
}

/// <summary>
/// Application-layer publishing contract invoked after Points & Rewards transactions commit.
/// </summary>
public interface IPointsRealtimeNotifier
{
    Task PublishInstituteUpdateAsync(
        Guid instituteId,
        PointsRealtimeEvent evt,
        CancellationToken ct = default
    );
}

/// <summary>
/// Subscription contract consumed by SSE endpoints to stream real-time signals to connected browsers.
/// </summary>
public interface IPointsRealtimeStream
{
    IAsyncEnumerable<PointsRealtimeEvent> SubscribeInstituteAsync(
        Guid instituteId,
        CancellationToken ct
    );
}

/// <summary>
/// Safe no-op fallback when no real-time hub implementation is registered.
/// </summary>
public sealed class NullPointsRealtimeNotifier : IPointsRealtimeNotifier
{
    public Task PublishInstituteUpdateAsync(
        Guid instituteId,
        PointsRealtimeEvent evt,
        CancellationToken ct = default
    ) => Task.CompletedTask;
}
