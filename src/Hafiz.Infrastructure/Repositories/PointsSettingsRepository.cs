using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Data;
using Hafiz.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hafiz.Infrastructure.Repositories;

public class PointsSettingsRepository : IPointsSettingsRepository
{
    private readonly ApplicationDbContext _context;

    public PointsSettingsRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<InstitutePointsSettings> GetOrCreateByInstituteIdAsync(
        Guid instituteId,
        CancellationToken ct = default
    )
    {
        var settings = await _context.InstitutePointsSettings.FirstOrDefaultAsync(
            s => s.InstituteId == instituteId,
            ct
        );

        if (settings != null)
            return settings;

        settings = new InstitutePointsSettings { InstituteId = instituteId };
        _context.InstitutePointsSettings.Add(settings);

        try
        {
            await _context.SaveChangesAsync(ct);
            return settings;
        }
        catch (DbUpdateException)
        {
            _context.Entry(settings).State = EntityState.Detached;
            return await _context.InstitutePointsSettings.FirstAsync(
                s => s.InstituteId == instituteId,
                ct
            );
        }
    }

    public async Task<InstitutePointsSettings?> GetByPublicTokenAsync(
        string token,
        CancellationToken ct = default
    )
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        return await _context
            .InstitutePointsSettings.AsNoTracking()
            .Include(s => s.Institute)
            .FirstOrDefaultAsync(
                s =>
                    s.Leaderboard.PublicAccessEnabled
                    && s.Leaderboard.IsEnabled
                    && s.Leaderboard.PublicAccessToken == token
                    && s.Institute.IsActive
                    && !s.Institute.IsDeleted,
                ct
            );
    }

    public async Task UpdateAsync(InstitutePointsSettings settings, CancellationToken ct = default)
    {
        _context.InstitutePointsSettings.Update(settings);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<List<InstitutePointsSettings>> GetAllWithAutoSeasonEnabledAsync(
        CancellationToken ct = default
    )
    {
        return await _context
            .InstitutePointsSettings.AsNoTracking()
            .Where(s =>
                s.Engine.IsEnabled
                && s.Season.AutoCreateNextSeason
                && s.Institute.IsActive
                && !s.Institute.IsDeleted
            )
            .ToListAsync(ct);
    }
}
