using Hafiz.Application.Interfaces.Services;
using Hafiz.Application.Services;
using Hafiz.Services;
using Hafiz.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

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

            return services;
        }
    }
}
