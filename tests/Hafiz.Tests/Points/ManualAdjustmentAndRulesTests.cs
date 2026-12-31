using System;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Hafiz.Tests.Points;

public class ManualAdjustmentAndRulesTests
{
    [Fact]
    public async Task ManualAdjustment_CreatesAuditableTransactions_AndRejectsInvalidOrOverdraft()
    {
        await using var host = await PointsTestHost.CreateInMemoryAsync();
        var tenant = await host.SeedTenantAsync();

        using var scope = host.CreateScope();
        var adjustments = scope.ServiceProvider.GetRequiredService<IManualPointsAdjustmentService>();
        var query = scope.ServiceProvider.GetRequiredService<IPointsQueryService>();
        var ledgerRepo = scope.ServiceProvider.GetRequiredService<IPointsLedgerRepository>();

        // Reject missing reason
        var noReason = await adjustments.ApplyManualAdjustmentAsync(
            tenant.InstituteId,
            new ManualPointsAdjustmentDto
            {
                StudentId = tenant.PrimaryStudentId,
                Amount = 20m,
                Reason = "",
            },
            tenant.AdminId
        );
        Assert.False(noReason.Success);

        // Credit +50
        var credit = await adjustments.ApplyManualAdjustmentAsync(
            tenant.InstituteId,
            new ManualPointsAdjustmentDto
            {
                StudentId = tenant.PrimaryStudentId,
                Amount = 50m,
                Reason = "تميز في حفظ السور",
                IncludeInActiveSeason = true,
            },
            tenant.AdminId
        );
        Assert.True(credit.Success);
        Assert.NotNull(credit.TransactionId);

        // Reject debit exceeding balance when AllowNegativeBalance is false
        var overdraft = await adjustments.ApplyManualAdjustmentAsync(
            tenant.InstituteId,
            new ManualPointsAdjustmentDto
            {
                StudentId = tenant.PrimaryStudentId,
                Amount = -80m,
                Reason = "خصم يتجاوز الرصيد",
            },
            tenant.AdminId
        );
        Assert.False(overdraft.Success);

        // Valid debit -20 (Available drops to 30, Lifetime stays 50!)
        var debit = await adjustments.ApplyManualAdjustmentAsync(
            tenant.InstituteId,
            new ManualPointsAdjustmentDto
            {
                StudentId = tenant.PrimaryStudentId,
                Amount = -20m,
                Reason = "مخالفة سلوكية",
                IncludeInActiveSeason = true,
            },
            tenant.AdminId
        );
        Assert.True(debit.Success);

        var balance = await query.GetStudentBalanceAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId
        );
        Assert.Equal(50m, balance.LifetimePoints);
        Assert.Equal(30m, balance.AvailablePoints);
        Assert.Equal(30m, balance.SeasonPoints);

        var (life, avail, season) = await ledgerRepo.ComputeAuthoritativeLedgerTotalsAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId,
            tenant.ActiveSeasonId
        );
        Assert.Equal(50m, life);
        Assert.Equal(30m, avail);
        Assert.Equal(30m, season);
    }

    [Fact]
    public async Task PointsRuleValidator_PreventsConflictingOverlappingActiveRulesAndInvalidConfigs()
    {
        await using var host = await PointsTestHost.CreateInMemoryAsync();
        var tenant = await host.SeedTenantAsync();

        using var scope = host.CreateScope();
        var ruleService = scope.ServiceProvider.GetRequiredService<IPointsRuleService>();

        // 1. Overlapping duplicate active rule for AttendancePresent (Fixed) must be rejected
        var duplicate = await ruleService.CreateAsync(
            tenant.InstituteId,
            new SavePointsRuleDto
            {
                Name = "حضور مكرر متعارض",
                Category = PointsActivityCategory.Attendance,
                ActivityType = PointsActivityType.AttendancePresent,
                CalculationUnit = PointsCalculationUnit.Fixed,
                PointsValue = 25m,
                IsActive = true,
            },
            tenant.AdminId
        );
        Assert.False(duplicate.Success);

        // 2. Positive points for unexcused absence must be rejected
        var invalidSign = await ruleService.CreateAsync(
            tenant.InstituteId,
            new SavePointsRuleDto
            {
                Name = "غياب موجب غير منطقي",
                Category = PointsActivityCategory.Attendance,
                ActivityType = PointsActivityType.AttendanceUnexcusedAbsence,
                CalculationUnit = PointsCalculationUnit.Fixed,
                PointsValue = 10m,
                IsActive = false,
            },
            tenant.AdminId
        );
        Assert.False(invalidSign.Success);

        // 3. Daily cap lower than session cap must be rejected
        var invalidCaps = await ruleService.CreateAsync(
            tenant.InstituteId,
            new SavePointsRuleDto
            {
                Name = "سقف متناقض",
                Category = PointsActivityCategory.CustomActivity,
                ActivityType = PointsActivityType.CustomActivity,
                CustomActivityCode = "CAP_TEST",
                CalculationUnit = PointsCalculationUnit.Fixed,
                PointsValue = 10m,
                MaxPointsPerSession = 100m,
                MaxPointsPerDay = 50m,
                IsActive = true,
            },
            tenant.AdminId
        );
        Assert.False(invalidCaps.Success);
    }
}
