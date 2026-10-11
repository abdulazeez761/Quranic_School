using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Hafiz.Domain.Common;

namespace Hafiz.Domain.Entities;

public class QuranRiwaya : ISoftDeletable
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    // Null means global entry accessible to all institutes; non-null is custom institute entry.
    public Guid? InstituteId { get; set; }

    [ForeignKey(nameof(InstituteId))]
    public Institute? Institute { get; set; }

    [Required]
    [StringLength(100)]
    public string Qiraah { get; set; } = string.Empty; // e.g. عاصم، نافع

    [StringLength(100)]
    public string? Rawi { get; set; } // e.g. حفص، ورش

    [StringLength(150)]
    public string? Tariq { get; set; } // e.g. الشاطبية، طيبة النشر

    [Required]
    [StringLength(250)]
    public string DisplayName { get; set; } = string.Empty; // e.g. حفص عن عاصم من طريق الشاطبية

    public bool IsCompound { get; set; } = false; // e.g. جمع القراءات العشر الصغرى/الكبرى

    public int Order { get; set; } = 0;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Implementation of ISoftDeletable
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    // Navigations
    public ICollection<SanadChain> SanadChains { get; set; } = new List<SanadChain>();
    public ICollection<StudentSanadTrack> Tracks { get; set; } = new List<StudentSanadTrack>();
    public ICollection<StudentSanad> StudentSanads { get; set; } = new List<StudentSanad>();
}
