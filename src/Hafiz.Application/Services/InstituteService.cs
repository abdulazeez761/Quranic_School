using Hafiz.Application.Interfaces;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Entities;
using Hafiz.DTOs;
using Hafiz.Models;
using Hafiz.Repositories.Interfaces;
using Hafiz.Services.Interfaces;

namespace Hafiz.Services
{
    public class InstituteService : IInstituteService
    {
        private readonly IInstituteRepository _instituteRepository;
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ICertificateTemplateService _certificateTemplates;
        private readonly IInstituteSettingsService _instituteSettingsService;
        private readonly IPointsSettingsService _pointsSettingsService;
        private readonly IPointsRuleService _pointsRuleService;
        private readonly IPointsSeasonService _pointsSeasonService;

        public InstituteService(
            IInstituteRepository instituteRepository,
            IUserRepository userRepository,
            IPasswordHasher passwordHasher,
            ICertificateTemplateService certificateTemplates,
            IInstituteSettingsService instituteSettingsService,
            IPointsSettingsService pointsSettingsService,
            IPointsRuleService pointsRuleService,
            IPointsSeasonService pointsSeasonService
        )
        {
            _instituteRepository = instituteRepository;
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
            _certificateTemplates = certificateTemplates;
            _instituteSettingsService = instituteSettingsService;
            _pointsSettingsService = pointsSettingsService;
            _pointsRuleService = pointsRuleService;
            _pointsSeasonService = pointsSeasonService;
        }

        public Task<List<Institute>> GetAllAsync()
        {
            return _instituteRepository.GetAllAsync();
        }

        public Task<Institute> GetByIdAsync(Guid id)
        {
            return _instituteRepository.GetByIdAsync(id);
        }

        public async Task<Institute> CreateAsync(
            string name,
            string? description,
            string? address,
            string? phoneNumber
        )
        {
            var institute = new Institute
            {
                Name = name,
                Description = description,
                Address = address,
                PhoneNumber = phoneNumber,
            };
            var createdInstitute = await _instituteRepository.CreateAsync(institute);
            await _certificateTemplates.SeedDefaultTemplatesForInstituteAsync(createdInstitute.Id);
            await _instituteSettingsService.EnsureExistsAsync(createdInstitute.Id);
            await _pointsSettingsService.EnsureInitializedAsync(createdInstitute.Id);
            await _pointsRuleService.SeedDefaultRulesForInstituteAsync(createdInstitute.Id);
            await _pointsSeasonService.EnsureActiveSeasonAsync(createdInstitute.Id);
            return createdInstitute;
        }

        public async Task<(bool Success, string ErrorMessage)> UpdateAsync(UpdateInstituteDto dto)
        {
            var institute = await _instituteRepository.GetByIdAsync(dto.Id);
            if (institute == null)
                return (false, "المركز غير موجود.");

            if (!string.Equals(institute.Name, dto.Name, StringComparison.Ordinal)
                && await _instituteRepository.NameExistsAsync(dto.Name))
                return (false, "اسم المركز مستخدم بالفعل.");

            institute.Name = dto.Name;
            institute.Description = dto.Description;
            institute.Address = dto.Address;
            institute.PhoneNumber = dto.PhoneNumber;
            institute.IsActive = dto.IsActive;

            await _instituteRepository.UpdateAsync(institute);
            return (true, "تم تحديث المركز بنجاح.");
        }

        public async Task<(bool Success, bool IsActive, string Message)> ToggleActiveAsync(Guid id)
        {
            var institute = await _instituteRepository.GetByIdAsync(id);
            if (institute == null || institute.IsDeleted)
                return (false, false, "تعذر العثور على المركز النشط.");

            institute.IsActive = !institute.IsActive;
            await _instituteRepository.UpdateAsync(institute);
            return (
                true,
                institute.IsActive,
                institute.IsActive
                    ? $"تم تفعيل المركز «{institute.Name}» بنجاح."
                    : $"تم إيقاف المركز «{institute.Name}» مؤقتاً بنجاح."
            );
        }

        public Task DeleteAsync(Guid id)
        {
            return _instituteRepository.DeleteAsync(id);
        }

        public async Task<(bool Success, string ErrorMessage)> CreateInstituteWithAdminAsync(
            CreateInstituteDto dto
        )
        {
            // Check if institute name already exists
            if (await _instituteRepository.NameExistsAsync(dto.InstituteName))
                return (false, "اسم المركز مستخدم بالفعل.");

            // Check if admin username already exists
            if (await _userRepository.GetByUsernameAsync(dto.AdminUsername) is not null)
                return (false, "اسم المستخدم مستخدم بالفعل.");

            // Create the institute
            var institute = new Institute
            {
                Name = dto.InstituteName,
                Description = dto.Description,
                Address = dto.Address,
                PhoneNumber = dto.InstitutePhone,
            };

            var createdInstitute = await _instituteRepository.CreateAsync(institute);
            if (createdInstitute == null)
                return (false, "حدث خطأ أثناء إنشاء المركز.");

            // Create the admin user for this institute
            var adminUser = new User
            {
                Username = dto.AdminUsername,
                FirstName = dto.AdminFirstName,
                SecondName = dto.AdminSecondName,
                PhoneNumber = dto.AdminPhoneNumber,
                Email = dto.AdminEmail,
                Password = _passwordHasher.HashPassword(dto.AdminPassword),
                Role = UserRole.Admin,
                InstituteId = createdInstitute.Id,
            };

            await _userRepository.AddAsync(adminUser);

            // Set the manager of the institute
            createdInstitute.ManagerId = adminUser.Id;
            await _instituteRepository.UpdateAsync(createdInstitute);
            await _certificateTemplates.SeedDefaultTemplatesForInstituteAsync(createdInstitute.Id, adminUser.Id);
            await _instituteSettingsService.EnsureExistsAsync(createdInstitute.Id);
            await _pointsSettingsService.EnsureInitializedAsync(createdInstitute.Id);
            await _pointsRuleService.SeedDefaultRulesForInstituteAsync(createdInstitute.Id, adminUser.Id);
            await _pointsSeasonService.EnsureActiveSeasonAsync(createdInstitute.Id);

            return (true, "تم إنشاء المركز والمدير بنجاح.");
        }

        public Task<List<User>> GetInstituteAdminsAsync(Guid instituteId)
        {
            return _instituteRepository.GetInstituteAdminsAsync(instituteId);
        }

        public Task<int> GetStudentCountAsync(Guid instituteId)
        {
            return _instituteRepository.GetInstituteStudentCountAsync(instituteId);
        }

        public Task<int> GetTeacherCountAsync(Guid instituteId)
        {
            return _instituteRepository.GetInstituteTeacherCountAsync(instituteId);
        }

        public Task<int> GetClassCountAsync(Guid instituteId)
        {
            return _instituteRepository.GetInstituteClassCountAsync(instituteId);
        }

        public Task<bool> RestoreInstituteAsync(Guid instituteId)
        {
            return _instituteRepository.RestoreInstituteAsync(instituteId);
        }

        public Task<List<Institute>> GetArchivedInstitutesAsync()
        {
            return _instituteRepository.GetArchivedInstitutesAsync();
        }

        public Task<(int activeCount, int archivedCount)> GetCountsAsync()
        {
            return _instituteRepository.GetCountsAsync();
        }
    }
}
