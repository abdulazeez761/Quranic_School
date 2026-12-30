using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Hafiz.Domain.Common;
using Hafiz.Domain.Enums;
using Hafiz.Models.enums;

namespace Hafiz.Models
{
    public class Student : ISoftDeletable
    {
        [Key]
        [Required(ErrorMessage = "User ID is required.")]
        [ForeignKey("StudentInfo")]
        public Guid UserId { get; set; }

        public Guid? ClassId { get; set; }

        [ForeignKey("Parent")]
        public Guid? ParentId { get; set; }

        [Required(ErrorMessage = "Memorized Juz is required.")]
        [Range(0, 30, ErrorMessage = "Memorized Juz must be between 0 and 30.")]
        public int MemorizedJuz { get; set; }

        // Pages memorized inside the system AFTER joining (cumulative).
        // Total memorized pages = MemorizedJuz * 20 + MemorizedPages.
        [Column(TypeName = "decimal(7,2)")]
        public decimal MemorizedPages { get; set; }

        // Pages reviewed inside the system (cumulative).
        [Column(TypeName = "decimal(7,2)")]
        public decimal ReviewedPages { get; set; }

        [Required(ErrorMessage = "Tajwid Level is required.")]
        [Display(Name = "Tajwid Level")]
        public TajwidLevel TajwidLevel { get; set; }

        [Required]
        public Sex sex { get; set; }

        [Required(ErrorMessage = "Date of Birth is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date of Birth")]
        public DateTime DateOfBirth { get; set; }

        [Display(Name = "Student Info")]
        [ForeignKey("UserId")]
        public User StudentInfo { get; set; }

        [ForeignKey("ParentId")]
        public Parent? Parent { get; set; }

        [Display(Name = "Assigned Classes")]
        public ICollection<Class> Classes { get; set; } = new List<Class>();

        public ICollection<StudentAttendance> Attendances { get; set; } =
            new List<StudentAttendance>();

        public ICollection<WirdAssignment> wirds { get; set; } = new List<WirdAssignment>();
        public ICollection<Hafiz.Domain.Entities.StudentSanadTrack> SanadTracks { get; set; } =
            new List<Hafiz.Domain.Entities.StudentSanadTrack>();
        public ICollection<Hafiz.Domain.Entities.StudentSanad> Sanads { get; set; } =
            new List<Hafiz.Domain.Entities.StudentSanad>();

        // Implementation of ISoftDeletable

        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }
        public Guid? DeletedBy { get; set; }

        // this field prevent the loop of auto archiving ex: if the student last wird was 2mths ago and he is back the system will re archive it auto rearchive it again
        public DateTime? RestoredAt { get; set; }
        public StudentArchiveReason? ArchiveReason { get; set; }
    }
}
