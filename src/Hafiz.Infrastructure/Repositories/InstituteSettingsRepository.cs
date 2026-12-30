using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Data;
using Hafiz.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hafiz.Infrastructure.Repositories
{
    public class InstituteSettingsRepository : IInstituteSettingsRepository
    {
        private readonly ApplicationDbContext _context;

        public InstituteSettingsRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<InstituteSettings> GetOrCreateByInstituteIdAsync(
            Guid instituteId,
            CancellationToken ct = default
        )
        {
            var settings = await _context.InstituteSettings.FirstOrDefaultAsync(
                s => s.InstituteId == instituteId,
                ct
            );

            if (settings != null)
                return settings;

            settings = new InstituteSettings { InstituteId = instituteId };
            _context.InstituteSettings.Add(settings);

            try
            {
                await _context.SaveChangesAsync(ct);
                return settings;
            }
            catch (DbUpdateException)
            {
                _context.Entry(settings).State = EntityState.Detached;
                return await _context.InstituteSettings.FirstAsync(
                    s => s.InstituteId == instituteId,
                    ct
                );
            }
        }

        public async Task UpdateAsync(InstituteSettings settings, CancellationToken ct = default)
        {
            _context.InstituteSettings.Update(settings);
            await _context.SaveChangesAsync(ct);
        }

        public async Task<List<InstituteSettings>> GetEnabledForAutoArchiveAsync(
            CancellationToken ct = default
        )
        {
            return await _context
                .InstituteSettings.AsNoTracking()
                .Where(s => s.StudentInactivity.AutoArchiveEnabled && s.Institute.IsActive)
                .ToListAsync(ct);
        }

        public async Task UpdateLastAutoArchiveRunAsync(
            Guid instituteId,
            DateTime runAtUtc,
            CancellationToken ct = default
        )
        {
            var settings = await _context.InstituteSettings.FirstOrDefaultAsync(
                s => s.InstituteId == instituteId,
                ct
            );

            if (settings == null)
                return;

            settings.StudentInactivity.LastRunAtUtc = runAtUtc;
            await _context.SaveChangesAsync(ct);
        }
    }
}
