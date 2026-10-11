using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Application.DTO.Sanad;

public class SanadWirdItemDto
{
    public Guid? SessionId { get; set; }
    public int Type { get; set; }
    public decimal? Amount { get; set; }
    public WirdUnit? AmountUnit { get; set; } = WirdUnit.Pages;
    public decimal? EquivalentPages { get; set; }
    public Surah? FromSurah { get; set; }
    public string? FromAyah { get; set; }
    public Surah? ToSurah { get; set; }
    public int? ToAyah { get; set; }
    public AssignmentStatus Status { get; set; } = AssignmentStatus.excellent;
    public string? Note { get; set; }
    public bool IsUpcoming { get; set; } = false;

    // Sanad Extras
    public int MajorMistakes { get; set; } = 0;
    public int MinorMistakes { get; set; } = 0;
    public int Prompts { get; set; } = 0;
    public SanadSessionResult Result { get; set; } = SanadSessionResult.Accepted;
    public string? ContinuityOverrideReason { get; set; }
}

public class RecordSanadSessionsDto
{
    public Guid? SessionId { get; set; }

    [Required]
    public Guid StudentId { get; set; }

    public Guid ClassId { get; set; }

    public DateTime AssignedDate { get; set; } = DateTime.Now;

    public List<SanadWirdItemDto>? Wirds { get; set; }

    // Range fields
    public decimal? Amount { get; set; }

    public WirdUnit? AmountUnit { get; set; } = WirdUnit.Pages;

    public decimal? EquivalentPages { get; set; }

    public Surah? FromSurah { get; set; }

    public string? FromAyah { get; set; }

    public Surah? ToSurah { get; set; }

    public int? ToAyah { get; set; }

    public AssignmentStatus Status { get; set; } = AssignmentStatus.excellent;

    public string? Note { get; set; }

    public bool IsUpcoming { get; set; } = false;

    // Sanad Extras
    public int MajorMistakes { get; set; } = 0;

    public int MinorMistakes { get; set; } = 0;

    public int Prompts { get; set; } = 0;

    public SanadSessionResult Result { get; set; } = SanadSessionResult.Accepted;

    public string? ContinuityOverrideReason { get; set; }

    public void Normalize()
    {
        if (Wirds != null && Wirds.Count > 0)
        {
            var first = Wirds[0];
            SessionId = first.SessionId ?? SessionId;
            Amount = first.Amount ?? Amount;
            AmountUnit = first.AmountUnit ?? AmountUnit;
            EquivalentPages = first.EquivalentPages ?? EquivalentPages;
            FromSurah = first.FromSurah ?? FromSurah;
            FromAyah = first.FromAyah ?? FromAyah;
            ToSurah = first.ToSurah ?? ToSurah;
            ToAyah = first.ToAyah ?? ToAyah;
            Status = first.Status;
            Note = first.Note ?? Note;
            IsUpcoming = first.IsUpcoming;
            MajorMistakes = first.MajorMistakes;
            MinorMistakes = first.MinorMistakes;
            Prompts = first.Prompts;
            Result = first.Result;
            ContinuityOverrideReason = first.ContinuityOverrideReason ?? ContinuityOverrideReason;
        }
    }
}

public class UpdateSanadSessionStatusDto
{
    public Guid SessionId { get; set; }
    public AssignmentStatus Status { get; set; }
    public SanadSessionResult? Result { get; set; }
}

public class UpdateSanadSessionNoteDto
{
    public Guid SessionId { get; set; }
    public string? Note { get; set; }
}
