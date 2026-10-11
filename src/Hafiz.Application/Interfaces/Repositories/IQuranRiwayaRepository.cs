using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Domain.Entities;

namespace Hafiz.Repositories.Interfaces;

public interface IQuranRiwayaRepository
{
    Task<QuranRiwaya?> GetByIdAsync(Guid id);
    Task<List<QuranRiwaya>> GetAllAvailableAsync(Guid? instituteId = null, bool includeInactive = false);
    Task<QuranRiwaya> AddAsync(QuranRiwaya riwaya);
    Task<bool> UpdateAsync(QuranRiwaya riwaya);
    Task<bool> DeleteAsync(Guid id, Guid? instituteId = null);
    Task<bool> ExistsAsync(Guid id);
}
