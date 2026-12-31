using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Application.DTO.SuperAdmin;

namespace Hafiz.Application.Interfaces.Services
{
    public interface IPlatformStatsService
    {
        Task<PlatformStatsDto> GetPlatformStatsAsync();
        Task<Dictionary<Guid, InstituteSummaryStatsDto>> GetAllInstituteSummariesAsync();
        Task<InstituteDetailedStatsDto> GetInstituteDetailedStatsAsync(Guid instituteId);
    }
}
