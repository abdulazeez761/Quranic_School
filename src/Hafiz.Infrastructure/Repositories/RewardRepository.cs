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

public class RewardRepository : IRewardRepository
{
    private readonly ApplicationDbContext _context;

    public RewardRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Reward?> GetByIdAsync(
        Guid id,
        Guid instituteId,
        CancellationToken ct = default
    )
    {
        return await _context.Rewards.FirstOrDefaultAsync(
            r => r.Id == id && r.InstituteId == instituteId,
            ct
        );
    }

    public async Task<List<Reward>> GetByInstituteAsync(
        Guid instituteId,
        bool activeOnly = false,
        CancellationToken ct = default
    )
    {
        var query = _context.Rewards.AsNoTracking().Where(r => r.InstituteId == instituteId);

        if (activeOnly)
            query = query.Where(r => r.IsActive);

        return await query
            .OrderBy(r => r.DisplayOrder)
            .ThenBy(r => r.Name)
            .ToListAsync(ct);
    }

    public async Task AddAsync(Reward reward, CancellationToken ct = default)
    {
        _context.Rewards.Add(reward);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Reward reward, CancellationToken ct = default)
    {
        reward.ConcurrencyStamp = Guid.NewGuid();
        _context.Rewards.Update(reward);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<bool> SoftDeleteAsync(
        Guid id,
        Guid instituteId,
        Guid? deletedByUserId,
        CancellationToken ct = default
    )
    {
        var reward = await _context.Rewards.FirstOrDefaultAsync(
            r => r.Id == id && r.InstituteId == instituteId,
            ct
        );

        if (reward == null)
            return false;

        reward.IsActive = false;
        reward.DeletedBy = deletedByUserId;
        _context.Rewards.Remove(reward);
        await _context.SaveChangesAsync(ct);
        return true;
    }
}
