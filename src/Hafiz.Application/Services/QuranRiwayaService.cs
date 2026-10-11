using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Domain.Entities;
using Hafiz.Repositories.Interfaces;

namespace Hafiz.Application.Services;

/// <summary>Catalog of Qira'at / Riwayat. Global entries (InstituteId == null) are read-only for institutes.</summary>
public class QuranRiwayaService : IQuranRiwayaService
{
    private readonly IQuranRiwayaRepository _repository;

    public QuranRiwayaService(IQuranRiwayaRepository repository)
    {
        _repository = repository;
    }

    public Task<List<QuranRiwaya>> GetAllAvailableAsync(Guid? instituteId = null, bool includeInactive = false) =>
        _repository.GetAllAvailableAsync(instituteId, includeInactive);

    public Task<QuranRiwaya?> GetByIdAsync(Guid id) => _repository.GetByIdAsync(id);

    public async Task<(bool Success, string Message, QuranRiwaya? Riwaya)> CreateAsync(QuranRiwaya riwaya, Guid? instituteId)
    {
        var validation = Validate(riwaya);
        if (validation != null)
            return (false, validation, null);

        var available = await _repository.GetAllAvailableAsync(instituteId, includeInactive: true);
        if (available.Any(r => IsSame(r, riwaya)))
            return (false, "هذه الرواية موجودة مسبقاً في الفهرس", null);

        riwaya.Id = Guid.NewGuid();
        riwaya.InstituteId = instituteId;
        riwaya.Qiraah = riwaya.Qiraah.Trim();
        riwaya.Rawi = Normalize(riwaya.Rawi);
        riwaya.Tariq = Normalize(riwaya.Tariq);
        riwaya.DisplayName = string.IsNullOrWhiteSpace(riwaya.DisplayName)
            ? BuildDisplayName(riwaya)
            : riwaya.DisplayName.Trim();
        riwaya.CreatedAt = DateTime.UtcNow;

        var saved = await _repository.AddAsync(riwaya);
        return (true, "تمت إضافة الرواية بنجاح", saved);
    }

    public async Task<(bool Success, string Message)> UpdateAsync(QuranRiwaya riwaya, Guid? instituteId)
    {
        var existing = await _repository.GetByIdAsync(riwaya.Id);
        if (existing == null)
            return (false, "الرواية غير موجودة");

        if (existing.InstituteId != instituteId)
            return (false, "لا يمكن تعديل الروايات العامة أو روايات مؤسسة أخرى");

        var validation = Validate(riwaya);
        if (validation != null)
            return (false, validation);

        existing.Qiraah = riwaya.Qiraah.Trim();
        existing.Rawi = Normalize(riwaya.Rawi);
        existing.Tariq = Normalize(riwaya.Tariq);
        existing.DisplayName = string.IsNullOrWhiteSpace(riwaya.DisplayName)
            ? BuildDisplayName(existing)
            : riwaya.DisplayName.Trim();
        existing.IsCompound = riwaya.IsCompound;
        existing.Order = riwaya.Order;
        existing.IsActive = riwaya.IsActive;

        var ok = await _repository.UpdateAsync(existing);
        return (ok, ok ? "تم تحديث الرواية بنجاح" : "لم يتم إجراء أي تغيير");
    }

    public async Task<(bool Success, string Message)> DeleteAsync(Guid id, Guid? instituteId)
    {
        var existing = await _repository.GetByIdAsync(id);
        if (existing == null)
            return (false, "الرواية غير موجودة");

        if (existing.InstituteId != instituteId)
            return (false, "لا يمكن حذف الروايات العامة أو روايات مؤسسة أخرى");

        // Soft delete keeps historic tracks and sanads pointing to a valid row.
        existing.IsDeleted = true;
        existing.DeletedAt = DateTime.UtcNow;
        existing.IsActive = false;
        var ok = await _repository.UpdateAsync(existing);
        return (ok, ok ? "تم حذف الرواية بنجاح" : "فشل حذف الرواية");
    }

    private static string? Validate(QuranRiwaya riwaya) =>
        string.IsNullOrWhiteSpace(riwaya.Qiraah) ? "اسم القراءة مطلوب" : null;

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsSame(QuranRiwaya a, QuranRiwaya b) =>
        string.Equals(a.Qiraah?.Trim(), b.Qiraah?.Trim(), StringComparison.Ordinal)
        && string.Equals(Normalize(a.Rawi), Normalize(b.Rawi), StringComparison.Ordinal)
        && string.Equals(Normalize(a.Tariq), Normalize(b.Tariq), StringComparison.Ordinal);

    private static string BuildDisplayName(QuranRiwaya r)
    {
        var name = string.IsNullOrWhiteSpace(r.Rawi) ? r.Qiraah : $"{r.Rawi} عن {r.Qiraah}";
        return string.IsNullOrWhiteSpace(r.Tariq) ? name : $"{name} من {r.Tariq}";
    }
}

