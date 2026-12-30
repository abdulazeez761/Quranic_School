using System;
using Hafiz.Application.DTO.Settings;

namespace Hafiz.Web.Models
{
    public class InstituteSettingsViewModel
    {
        public UpdateStudentInactivitySettingsDto StudentInactivity { get; set; } = new();
        public UpdateAttendanceSettingsDto Attendance { get; set; } = new();
        public DateTime? LastAutoArchiveRunAtLocal { get; set; }
        public DateTime? UpdatedAtLocal { get; set; }
        public int AutoArchivedStudentsCount { get; set; }
    }
}
