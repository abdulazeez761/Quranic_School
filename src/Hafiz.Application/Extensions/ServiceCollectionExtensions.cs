using Hafiz.Application.Interfaces.Services;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Application.Services;
using Hafiz.Application.Services.Points;
using Hafiz.Application.Services.Points.Evaluators;
using Hafiz.Services;
using Hafiz.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Hafiz.Application.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ITeacherService, TeacherService>();
            services.AddScoped<IStudentService, StudentService>();
            services.AddScoped<IParentService, ParentService>();
            services.AddScoped<IClassService, ClassService>();
            services.AddScoped<ITeacherAttendanceService, TeacherAttendanceService>();
            services.AddScoped<IStudentAttendanceService, StudentAttendanceService>();
            services.AddScoped<IWirdService, WirdService>();
            services.AddScoped<IParentNoteService, ParentNoteService>();
            services.AddScoped<IInstituteService, InstituteService>();
            services.AddScoped<IStudentRoutinePlanService, StudentRoutinePlanService>();
            services.AddScoped<IStudentWirdService, StudentWirdService>();
            services.AddScoped<IStudyProgramService, StudyProgramService>();
            services.AddScoped<IMatnService, MatnService>();
            services.AddScoped<IMatnAssignmentService, MatnAssignmentService>();
            services.AddScoped<IStudentMatnProgressService, StudentMatnProgressService>();
            services.AddScoped<ICertificateService, CertificateService>();
            services.AddScoped<ICertificateTemplateService, CertificateTemplateService>();
            services.AddScoped<ICertificateIssuanceService, CertificateIssuanceService>();
            services.AddScoped<IMatnReferenceService, MatnReferenceService>();
            services.AddScoped<IInstituteSettingsService, InstituteSettingsService>();
            services.AddScoped<IStudentInactivityService, StudentInactivityService>();
            services.AddScoped<IContactMessageService, ContactMessageService>();

            // Sanad & Ijaza Services
            services.AddScoped<IQuranRiwayaService, QuranRiwayaService>();
            services.AddScoped<ISanadChainService, SanadChainService>();
            services.AddScoped<ISanadTrackService, SanadTrackService>();
            services.AddScoped<ISanadSessionService, SanadSessionService>();
            services.AddScoped<ISanadEvaluationService, SanadEvaluationService>();
            services.AddScoped<IStudentSanadService, StudentSanadService>();

            // Points, Rewards & Leaderboard Services
            services.TryAddSingleton<IPointsRealtimeNotifier, NullPointsRealtimeNotifier>();
            services.AddScoped<IPointsSettingsService, PointsSettingsService>();
            services.AddScoped<IPointsRuleValidator, PointsRuleValidator>();
            services.AddScoped<IPointsRuleService, PointsRuleService>();
            services.AddScoped<IPointsCapEnforcer, PointsCapEnforcer>();
            services.AddScoped<IPointsEngine, PointsEngine>();
            services.AddScoped<IPointsActivityDispatcher, PointsActivityDispatcher>();
            services.AddScoped<IPointsQueryService, PointsQueryService>();
            services.AddScoped<IManualPointsAdjustmentService, ManualPointsAdjustmentService>();
            services.AddScoped<IPointsSeasonService, PointsSeasonService>();
            services.AddScoped<ILeaderboardService, LeaderboardService>();
            services.AddScoped<IRewardService, RewardService>();
            services.AddScoped<IRewardRedemptionService, RewardRedemptionService>();

            // Extensible Activity Evaluators (Open/Closed Strategy Registry)
            services.AddScoped<IPointsActivityEvaluator, AttendancePointsEvaluator>();
            services.AddScoped<IPointsActivityEvaluator, MemorizationPointsEvaluator>();
            services.AddScoped<IPointsActivityEvaluator, RevisionPointsEvaluator>();
            services.AddScoped<IPointsActivityEvaluator, TajwidPointsEvaluator>();
            services.AddScoped<IPointsActivityEvaluator, ScientificProgramPointsEvaluator>();
            services.AddScoped<IPointsActivityEvaluator, SanadPointsEvaluator>();
            services.AddScoped<IPointsActivityEvaluator, CompetitionPointsEvaluator>();
            services.AddScoped<IPointsActivityEvaluator, CustomActivityPointsEvaluator>();

            return services;
        }
    }
}
