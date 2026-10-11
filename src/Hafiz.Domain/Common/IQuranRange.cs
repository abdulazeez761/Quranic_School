using System;
using Hafiz.Models;

namespace Hafiz.Domain.Common;

public interface IQuranRange
{
    Guid Id { get; }
    decimal? Amount { get; }
    WirdUnit? AmountUnit { get; }
    decimal? EquivalentPages { get; }
    Surah? FromSurah { get; }
    string? FromAyah { get; }
    Surah? ToSurah { get; }
    int? ToAyah { get; }
    DateTime AssignedDate { get; }
    AssignmentStatus Status { get; }
    string? Note { get; }
    bool IsUpcoming { get; }
    bool IsCompleted { get; }
}
