using System;
using System.Collections.Generic;

namespace Hafiz.Application.DTO.Sanad;

public class StudentSanadProfileDto
{
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public SanadTrackSummaryDto? ActiveTrack { get; set; }
    public List<StudentSanadDto> GrantedSanads { get; set; } = new();
    public List<SanadSessionDto> RecentSessions { get; set; } = new();
}
