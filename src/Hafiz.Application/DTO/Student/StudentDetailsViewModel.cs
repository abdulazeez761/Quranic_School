using System;
using System.Collections.Generic;
using Hafiz.Application.DTO.Sanad;
using Hafiz.DTOs.Matn;
using Hafiz.Models;
using StudentModel = Hafiz.Models.Student;

namespace Hafiz.DTOs.Student
{
    public class StudentDetailsViewModel
    {
        public StudentModel Student { get; set; } = new();
        public List<WirdAssignment> PaginatedWirds { get; set; } = new();
        public List<MatnAssignmentDto> MatnAssignments { get; set; } = new();
        public List<StudentMatnProgressDto> MatnProgresses { get; set; } = new();
        public int TotalMatnAssignments => MatnAssignments?.Count ?? 0;

        // Sanad & Ijaza Track, History and Achievements
        public StudentSanadProfileDto? SanadProfile { get; set; }
        public List<SanadTrackSummaryDto> AllSanadTracks { get; set; } = new();
        public List<SanadSessionDto> SanadSessions { get; set; } = new();
        public List<SanadEvaluationDto> SanadEvaluations { get; set; } = new();

        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int TotalWirds { get; set; }
        public int PageSize { get; set; } = 10;

        public bool HasPrevious => CurrentPage > 1;
        public bool HasNext => CurrentPage < TotalPages;
    }
}
