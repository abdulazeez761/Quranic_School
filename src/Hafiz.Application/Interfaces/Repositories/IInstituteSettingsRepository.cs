using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Domain.Entities;

namespace Hafiz.Application.Interfaces.Repositories
{
    public interface IInstituteSettingsRepository
    {
        Task<InstituteSettings> GetOrCreateByInstituteIdAsync(
            Guid instituteId,
            CancellationToken ct = default
        );
        Task UpdateAsync(InstituteSettings settings, CancellationToken ct = default);
        Task<List<InstituteSettings>> GetEnabledForAutoArchiveAsync(CancellationToken ct = default);
        Task UpdateLastAutoArchiveRunAsync(
            Guid instituteId,
            DateTime runAtUtc,
            CancellationToken ct = default
        );
    }
}
