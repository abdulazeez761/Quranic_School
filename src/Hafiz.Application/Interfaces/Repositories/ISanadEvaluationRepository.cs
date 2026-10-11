using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Domain.Entities;

namespace Hafiz.Repositories.Interfaces;

public interface ISanadEvaluationRepository
{
    Task<SanadEvaluation?> GetByIdAsync(Guid id);
    Task<List<SanadEvaluation>> GetEvaluationsByTrackIdAsync(Guid trackId);
    Task<SanadEvaluation?> GetLatestFinalExamAsync(Guid trackId);
    Task<SanadEvaluation> AddAsync(SanadEvaluation evaluation);
    Task<bool> UpdateAsync(SanadEvaluation evaluation);
    Task<bool> DeleteAsync(Guid id);
}
