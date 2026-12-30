using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Hafiz.Domain.Entities
{
    public class InstituteSettings
    {
        [Key, ForeignKey(nameof(Institute))]
        public Guid InstituteId { get; set; }

        public StudentInactivitySettings StudentInactivity { get; set; } = new();
        public AttendanceSettings Attendance { get; set; } = new();

        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
        public Guid? UpdatedBy { get; set; }

        public Institute Institute { get; set; } = null!;
    }
}
