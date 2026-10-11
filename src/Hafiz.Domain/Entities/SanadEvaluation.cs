using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Hafiz.Domain.Common;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Domain.Entities;

public class SanadEvaluation : ISoftDeletable
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid TrackId { get; set; }

    [ForeignKey(nameof(TrackId))]
    public StudentSanadTrack? Track { get; set; }

    [Required]
    public Guid ExaminerTeacherId { get; set; }

    [ForeignKey(nameof(ExaminerTeacherId))]
    public Teacher? ExaminerTeacher { get; set; }

    [Required]
    public SanadEvaluationType Type { get; set; } = SanadEvaluationType.FinalExam;

    [Required]
    public DateTime Date { get; set; } = DateTime.UtcNow;

    [Column(TypeName = "decimal(5,2)")]
    [Range(0, 100)]
    public decimal Score { get; set; }

    public bool Passed { get; set; } = true;

    [StringLength(200)]
    public string? CoveredRange { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Implementation of ISoftDeletable
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
