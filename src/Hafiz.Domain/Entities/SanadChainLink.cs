using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Hafiz.Domain.Entities;

public class SanadChainLink
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid SanadChainId { get; set; }

    [ForeignKey(nameof(SanadChainId))]
    public SanadChain? SanadChain { get; set; }

    // 1 = direct sheikh, ascending up the chain
    [Required]
    public int Order { get; set; }

    [Required]
    [StringLength(200)]
    public string SheikhName { get; set; } = string.Empty;

    [StringLength(150)]
    public string? Title { get; set; } // e.g. شيخ عموم المقارئ، العلامة

    public int? DeathYearHijri { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }
}
