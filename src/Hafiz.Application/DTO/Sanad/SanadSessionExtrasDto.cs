using System;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.DTO.Sanad;

public class SanadSessionExtrasDto
{
    public Guid? SessionId { get; set; }
    public int MajorMistakes { get; set; } = 0;
    public int MinorMistakes { get; set; } = 0;
    public int Prompts { get; set; } = 0;
    public SanadSessionResult Result { get; set; } = SanadSessionResult.Accepted;
    public string? ContinuityOverrideReason { get; set; }
}
