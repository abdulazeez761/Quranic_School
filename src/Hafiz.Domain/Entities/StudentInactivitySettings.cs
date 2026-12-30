using System.ComponentModel.DataAnnotations;

namespace Hafiz.Domain.Entities
{
    public class StudentInactivitySettings
    {
        public bool AutoArchiveEnabled { get; set; } = false;

        [Range(7, 365)]
        public int ThresholdDays { get; set; } = 30;

        public bool CountExcusedAsActive { get; set; } = true;

        public bool RequireRecordedAbsence { get; set; } = false;

        public DateTime? LastRunAtUtc { get; set; }
    }
}
