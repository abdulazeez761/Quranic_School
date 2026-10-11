using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Domain.Entities;

namespace Hafiz.Application.Interfaces.Services;

public interface IQuranRiwayaService
{
    Task<List<QuranRiwaya>> GetAllAvailableAsync(Guid? instituteId = null, bool includeInactive = false);
    Task<QuranRiwaya?> GetByIdAsync(Guid id);
    Task<(bool Success, string Message, QuranRiwaya? Riwaya)> CreateAsync(QuranRiwaya riwaya, Guid? instituteId);
    Task<(bool Success, string Message)> UpdateAsync(QuranRiwaya riwaya, Guid? instituteId);
    Task<(bool Success, string Message)> DeleteAsync(Guid id, Guid? instituteId);
}
