using System;
using System.ComponentModel.DataAnnotations;

namespace Hafiz.Application.DTO.Sanad;

public class GrantSanadDto
{
    [Required]
    public Guid TrackId { get; set; }

    public Guid? SanadChainId { get; set; }

    [Range(0, 100)]
    public decimal? FinalScore { get; set; }

    [StringLength(150)]
    public string? GrantPlace { get; set; }

    [StringLength(50)]
    public string? GrantedAtHijri { get; set; }

    public bool IssueCertificate { get; set; } = true;

    public Guid? CertificateTemplateId { get; set; }

    public bool AdminOverride { get; set; } = false;

    public string? OverrideReason { get; set; }
}
