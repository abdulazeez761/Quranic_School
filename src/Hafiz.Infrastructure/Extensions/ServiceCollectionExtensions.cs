using Hafiz.Application.Interfaces;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Data;
using Hafiz.Infrastructure.Repositories;
using Hafiz.Infrastructure.Security;
using Hafiz.Infrastructure.Services;
using Hafiz.Repositories;
using Hafiz.Repositories.Interfaces;
using Hafiz.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hafiz.Infrastructure.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration
        )
        {
            // DbContext
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection"),
                    sqlOptions =>
                    {
                        sqlOptions.EnableRetryOnFailure();
                    }
                )
            );

            // Repositories
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<ITeacherRepository, TeacherRepository>();
            services.AddScoped<IStudentRepository, StudentRepository>();
            services.AddScoped<IParentRepository, ParentRepository>();
            services.AddScoped<IClassRepository, ClassRepository>();
            services.AddScoped<ITeacherAttendanceRepository, TeacherAttendanceRepository>();
            services.AddScoped<IStudentAttendanceRepository, StudentAttendanceRepository>();
            services.AddScoped<IWirdRepository, WirdRepository>();
            services.AddScoped<IParentNoteRepository, ParentNoteRepository>();
            services.AddScoped<IInstituteRepository, InstituteRepository>();
            services.AddScoped<IStudentRoutinePlanRepository, StudentRoutinePlanRepository>();
            services.AddScoped<IStudyProgramRepository, StudyProgramRepository>();
            services.AddScoped<IMatnRepository, MatnRepository>();
            services.AddScoped<IMatnAssignmentRepository, MatnAssignmentRepository>();
            services.AddScoped<IStudentMatnProgressRepository, StudentMatnProgressRepository>();
            services.AddScoped<ICertificateTemplateRepository, CertificateTemplateRepository>();
            services.AddScoped<ICertificateRepository, CertificateRepository>();
            services.AddScoped<IInstituteSettingsRepository, InstituteSettingsRepository>();
            services.AddScoped<IContactMessageRepository, ContactMessageRepository>();

            // Sanad & Ijaza Repositories
            services.AddScoped<IQuranRiwayaRepository, QuranRiwayaRepository>();
            services.AddScoped<ISanadChainRepository, SanadChainRepository>();
            services.AddScoped<IStudentSanadTrackRepository, StudentSanadTrackRepository>();
            services.AddScoped<ISanadSessionRepository, SanadSessionRepository>();
            services.AddScoped<ISanadEvaluationRepository, SanadEvaluationRepository>();
            services.AddScoped<IStudentSanadRepository, StudentSanadRepository>();

            // Points, Rewards & Leaderboard Repositories
            services.AddScoped<IPointsSettingsRepository, PointsSettingsRepository>();
            services.AddScoped<IPointsRuleRepository, PointsRuleRepository>();
            services.AddScoped<IPointsLedgerRepository, PointsLedgerRepository>();
            services.AddScoped<IPointsSeasonRepository, PointsSeasonRepository>();
            services.AddScoped<IRewardRepository, RewardRepository>();
            services.AddScoped<IRewardRedemptionRepository, RewardRedemptionRepository>();

            // Real-time Server-Sent Events (SSE) Pub/Sub Hub (Singleton per host, tenant-isolated)
            services.AddSingleton<InMemoryPointsRealtimeHub>();
            services.AddSingleton<IPointsRealtimeNotifier>(sp =>
                sp.GetRequiredService<InMemoryPointsRealtimeHub>()
            );
            services.AddSingleton<IPointsRealtimeStream>(sp =>
                sp.GetRequiredService<InMemoryPointsRealtimeHub>()
            );

            // Infrastructure services
            services.AddScoped<IPasswordHasher, PasswordHasher>();
            services.AddScoped<IMeetingService, MeetingService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IPlatformStatsService, PlatformStatsService>();
            services.AddScoped<ISuperAdminUserService, SuperAdminUserService>();
            services.AddScoped<IGoogleDriveUploader, GoogleDriveUploader>();
            services.AddScoped<IBackupService, BackupService>();
            services.AddScoped<IQRCodeService, QRCodeService>();

            // Static Reference Data Provider (Singleton in-memory cache)
            services.AddSingleton<
                Hafiz.Application.Interfaces.Data.IMatnDataProvider,
                MatnDataProvider
            >();

            return services;
        }
    }
}
