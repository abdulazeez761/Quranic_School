using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Sanad;
using Hafiz.Domain.Entities;

namespace Hafiz.Application.Interfaces.Services;

public interface ISanadEvaluationService
{
    Task<List<SanadEvaluationDto>> GetEvaluationsByTrackIdAsync(Guid trackId);
    Task<(bool Success, string Message, SanadEvaluation? Evaluation)> AddEvaluationAsync(SanadEvaluationDto dto, Guid examinerTeacherId, Guid instituteId);
    Task<(bool Success, string Message)> DeleteEvaluationAsync(Guid evaluationId, Guid instituteId);
}
