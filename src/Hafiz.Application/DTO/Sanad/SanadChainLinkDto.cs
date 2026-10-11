using System;

namespace Hafiz.Application.DTO.Sanad;

public class SanadChainLinkDto
{
    public Guid? Id { get; set; }
    public int Order { get; set; }
    public string SheikhName { get; set; } = string.Empty;
    public string? Title { get; set; }
    public int? DeathYearHijri { get; set; }
    public string? Note { get; set; }
}
