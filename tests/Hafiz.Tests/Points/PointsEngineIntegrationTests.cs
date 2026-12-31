using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.DTO.Wird;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Data;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.DTOs.Attendance;
using Hafiz.DTOs.Matn;
using Hafiz.Models;
using Hafiz.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Hafiz.Tests.Points;

public class PointsEngineIntegrationTests
{
    [Fact]
    public async Task Attendance_Present_AwardsBaseAndOnTimeBonus_AndPreventsDuplicates()
    {
        await using var host = await PointsTestHost.CreateInMemoryAsync();
        var tenant = await host.SeedTenantAsync();

        using var scope = host.CreateScope();
        var attendanceService = scope.ServiceProvider.GetRequiredService<IStudentAttendanceService>();
        var queryService = scope.ServiceProvider.GetRequiredService<IPointsQueryService>();
        var ledgerRepo = scope.ServiceProvider.GetRequiredService<IPointsLedgerRepository>();

        var date = new DateTime(2026, 12, 10);
        var dto = new SaveStudentAttendanceDto
        {
            StudentID = tenant.PrimaryStudentId,
            ClassID = tenant.ClassId,
            Date = date,
            Status = AttendanceStatus.Present,
        };

        // First recording: default Present (+10) + On-Time Bonus (+2) = +12
        var first = await attendanceService.AttendStudent(dto);
        Assert.True(first.Success);

        var balanceAfterFirst = await queryService.GetStudentBalanceAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId
        );
        Assert.Equal(12m, balanceAfterFirst.AvailablePoints);
        Assert.Equal(12m, balanceAfterFirst.LifetimePoints);
        Assert.Equal(12m, balanceAfterFirst.SeasonPoints);

        // Duplicate submission of the exact same attendance record must NOT award points twice
        var duplicate = await attendanceService.AttendStudent(dto);
        Assert.True(duplicate.Success);

        var balanceAfterDuplicate = await queryService.GetStudentBalanceAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId
        );
        Assert.Equal(12m, balanceAfterDuplicate.AvailablePoints);
        Assert.Equal(12m, balanceAfterDuplicate.LifetimePoints);

        // Verify persisted balance matches exact authoritative ledger SUM
        var (ledgerLife, ledgerAvail, ledgerSeason) =
            await ledgerRepo.ComputeAuthoritativeLedgerTotalsAsync(
                tenant.InstituteId,
                tenant.PrimaryStudentId,
                tenant.ActiveSeasonId
            );
        Assert.Equal(balanceAfterDuplicate.LifetimePoints, ledgerLife);
        Assert.Equal(balanceAfterDuplicate.AvailablePoints, ledgerAvail);
        Assert.Equal(balanceAfterDuplicate.SeasonPoints, ledgerSeason);
    }

    [Fact]
    public async Task Attendance_StatusChange_CreatesImmutableReversal_AndFloorsNegativeAtZero()
    {
        await using var host = await PointsTestHost.CreateInMemoryAsync();
        var tenant = await host.SeedTenantAsync();

        using var scope = host.CreateScope();
        var attendanceService = scope.ServiceProvider.GetRequiredService<IStudentAttendanceService>();
        var queryService = scope.ServiceProvider.GetRequiredService<IPointsQueryService>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var day1 = new DateTime(2026, 12, 1);
        // Unexcused absence (-10) when student has 0 balance must NOT go negative (AllowNegativeBalance = false)
        await attendanceService.AttendStudent(
            new SaveStudentAttendanceDto
            {
                StudentID = tenant.PrimaryStudentId,
                ClassID = tenant.ClassId,
                Date = day1,
                Status = AttendanceStatus.Absent,
            }
        );

        var balAfterAbsent = await queryService.GetStudentBalanceAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId
        );
        Assert.Equal(0m, balAfterAbsent.AvailablePoints);

        // Correct status on day1 from Absent -> Present: must reverse old entry immutably & award +12
        await attendanceService.AttendStudent(
            new SaveStudentAttendanceDto
            {
                StudentID = tenant.PrimaryStudentId,
                ClassID = tenant.ClassId,
                Date = day1,
                Status = AttendanceStatus.Present,
            }
        );

        var balAfterCorrection = await queryService.GetStudentBalanceAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId
        );
        Assert.Equal(12m, balAfterCorrection.AvailablePoints);

        // Late on day2: default AttendancePresent (+10) + Late deduction (-3) = +7 -> total 19
        await attendanceService.AttendStudent(
            new SaveStudentAttendanceDto
            {
                StudentID = tenant.PrimaryStudentId,
                ClassID = tenant.ClassId,
                Date = day1.AddDays(1),
                Status = AttendanceStatus.Late,
            }
        );

        var balAfterLate = await queryService.GetStudentBalanceAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId
        );
        Assert.Equal(19m, balAfterLate.AvailablePoints);

        // Excused on day3: default 0 points -> total stays 19
        await attendanceService.AttendStudent(
            new SaveStudentAttendanceDto
            {
                StudentID = tenant.PrimaryStudentId,
                ClassID = tenant.ClassId,
                Date = day1.AddDays(2),
                Status = AttendanceStatus.Excused,
            }
        );

        var balAfterExcused = await queryService.GetStudentBalanceAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId
        );
        Assert.Equal(19m, balAfterExcused.AvailablePoints);

        // Historical transactions were NEVER deleted; reversal row exists in ledger
        var allTx = await db
            .StudentPointsTransactions.AsNoTracking()
            .Where(t => t.StudentId == tenant.PrimaryStudentId)
            .ToListAsync();
        Assert.Contains(allTx, t => t.TransactionKind == PointsTransactionKind.Reversal);
        Assert.Contains(allTx, t => t.IsReversed);
    }

    [Fact]
    public async Task Attendance_FullWeekStreak_AwardsBonusOnFifthConsecutiveDay()
    {
        await using var host = await PointsTestHost.CreateInMemoryAsync();
        var tenant = await host.SeedTenantAsync();

        using var scope = host.CreateScope();
        var attendanceService = scope.ServiceProvider.GetRequiredService<IStudentAttendanceService>();
        var queryService = scope.ServiceProvider.GetRequiredService<IPointsQueryService>();

        var start = new DateTime(2026, 12, 1);
        for (int i = 0; i < 5; i++)
        {
            await attendanceService.AttendStudent(
                new SaveStudentAttendanceDto
                {
                    StudentID = tenant.PrimaryStudentId,
                    ClassID = tenant.ClassId,
                    Date = start.AddDays(i),
                    Status = AttendanceStatus.Present,
                }
            );
        }

        // 5 days * 12 pts (10 + 2 on-time) + 15 pts full-week streak bonus = 75 pts
        var balance = await queryService.GetStudentBalanceAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId
        );
        Assert.Equal(75m, balance.AvailablePoints);
    }

    [Fact]
    public async Task MemorizationAndRevision_GeneratePointsWithQualityAndMilestoneBonuses_AndRespectRuleEdits()
    {
        await using var host = await PointsTestHost.CreateInMemoryAsync();
        var tenant = await host.SeedTenantAsync();

        using var scope = host.CreateScope();
        var wirdService = scope.ServiceProvider.GetRequiredService<IWirdService>();
        var queryService = scope.ServiceProvider.GetRequiredService<IPointsQueryService>();
        var ruleService = scope.ServiceProvider.GetRequiredService<IPointsRuleService>();

        // Disable auto-mark attendance on wird for isolated memorization calculation test
        var instSettings = scope.ServiceProvider.GetRequiredService<Hafiz.Application.Interfaces.Services.IInstituteSettingsService>();
        await instSettings.UpdateAttendanceAsync(
            tenant.InstituteId,
            new Hafiz.Application.DTO.Settings.UpdateAttendanceSettingsDto { AutoMarkPresentOnWird = false },
            tenant.AdminId
        );

        // 1. Memorize 2 pages with Excellent quality:
        //    Base: 2 pages * 10 = 20
        //    Quality bonus (excellent): +5
        //    Milestone bonus (>= 2 pages): +10
        //    Total = 35
        var memWird = new WirdAssignment
        {
            Id = Guid.NewGuid(),
            Type = AssignmentType.Memorization,
            Amount = 2m,
            AmountUnit = WirdUnit.Pages,
            Status = AssignmentStatus.excellent,
        };

        var addMem = await wirdService.AddWirdAsync(
            new AssignWirdsBatchDto
            {
                StudentId = tenant.PrimaryStudentId,
                ClassId = tenant.ClassId,
                AssignedDate = DateTime.UtcNow,
                Wirds = new List<WirdAssignment> { memWird },
            }
        );
        Assert.True(addMem.IsSuccess);

        var balAfterMem = await queryService.GetStudentBalanceAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId
        );
        Assert.Equal(35m, balAfterMem.AvailablePoints);

        // 2. Revise 1 Juz with VeryGood quality:
        //    Base (Juz rule): 1 * 50 = 50
        //    Quality bonus (veryGood): +2
        //    Completion bonus (>= 1 Juz): +15
        //    Total added = 67 -> cumulative = 102
        var revWird = new WirdAssignment
        {
            Id = Guid.NewGuid(),
            Type = AssignmentType.Revision,
            Amount = 1m,
            AmountUnit = WirdUnit.Juz,
            Status = AssignmentStatus.veryGood,
        };

        var addRev = await wirdService.AddWirdAsync(
            new AssignWirdsBatchDto
            {
                StudentId = tenant.PrimaryStudentId,
                ClassId = tenant.ClassId,
                AssignedDate = DateTime.UtcNow,
                Wirds = new List<WirdAssignment> { revWird },
            }
        );
        Assert.True(addRev.IsSuccess);

        var balAfterRev = await queryService.GetStudentBalanceAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId
        );
        Assert.Equal(102m, balAfterRev.AvailablePoints);

        // 3. Edit the per-page memorization rule from 10 -> 50:
        //    Historical transactions MUST remain 102 (no retroactive mutation!)
        var memRules = await ruleService.GetRulesAsync(
            tenant.InstituteId,
            PointsActivityCategory.Memorization
        );
        var perPageRule = memRules.First(r =>
            r.ActivityType == PointsActivityType.QuranMemorization
            && r.CalculationUnit == PointsCalculationUnit.Page
        );
        var upd = await ruleService.UpdateAsync(
            tenant.InstituteId,
            perPageRule.Id,
            new SavePointsRuleDto
            {
                Id = perPageRule.Id,
                Name = perPageRule.Name,
                Description = perPageRule.Description,
                Category = perPageRule.Category,
                ActivityType = perPageRule.ActivityType,
                CalculationUnit = perPageRule.CalculationUnit,
                PointsValue = 50m,
                MinimumQuantity = perPageRule.MinimumQuantity,
                MaxPointsPerSession = 200m,
                MaxPointsPerDay = 300m,
                TriggerTiming = perPageRule.TriggerTiming,
                IsActive = true,
            },
            tenant.AdminId
        );
        Assert.True(upd.Success);

        var balAfterRuleChange = await queryService.GetStudentBalanceAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId
        );
        Assert.Equal(102m, balAfterRuleChange.AvailablePoints);

        // 4. Delete the memorization wird -> reverses original 35 points immutably -> balance becomes 67
        var deleted = await wirdService.DeleteWirdAssignment(memWird.Id, tenant.InstituteId);
        Assert.True(deleted);

        var balAfterDelete = await queryService.GetStudentBalanceAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId
        );
        Assert.Equal(67m, balAfterDelete.AvailablePoints);
    }

    [Fact]
    public async Task ScientificProgram_MatnProgressAndCustomActivity_GeneratePoints()
    {
        await using var host = await PointsTestHost.CreateInMemoryAsync();
        var tenant = await host.SeedTenantAsync();

        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var progressService = scope.ServiceProvider.GetRequiredService<IStudentMatnProgressService>();
        var ruleService = scope.ServiceProvider.GetRequiredService<IPointsRuleService>();
        var adjustmentService = scope.ServiceProvider.GetRequiredService<IManualPointsAdjustmentService>();
        var queryService = scope.ServiceProvider.GetRequiredService<IPointsQueryService>();

        var matn = new Matn
        {
            Id = Guid.NewGuid(),
            Title = "تحفة الأطفال",
            Category = MatnCategory.Tajweed,
            StudyProgramId = tenant.StudyProgramId,
            InstituteId = tenant.InstituteId,
            PassingGrade = 70m,
            IsActive = true,
        };
        db.Matns.Add(matn);
        await db.SaveChangesAsync();

        // Completing study (+25), full memorization (+50), passing exam (+30), AND sole Matn in program -> ProgramCompleted (+100) = 205
        var (ok, _, _) = await progressService.CreateOrUpdateAsync(
            new CreateStudentMatnProgressDto
            {
                StudentId = tenant.PrimaryStudentId,
                MatnId = matn.Id,
                StudyStatus = StudyStatus.Completed,
                MemorizationStatus = MemorizationStatus.Memorized,
                ExamStatus = ExamStatus.Passed,
                Score = 95m,
            },
            tenant.TeacherId
        );
        Assert.True(ok);

        var balAfterMatn = await queryService.GetStudentBalanceAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId
        );
        Assert.Equal(205m, balAfterMatn.AvailablePoints);

        // Extensible custom activity defined purely via rule config (no code changes!)
        var (ruleOk, _, customRule) = await ruleService.CreateAsync(
            tenant.InstituteId,
            new SavePointsRuleDto
            {
                Name = "مسابقة رمضان اليومية",
                Category = PointsActivityCategory.CustomActivity,
                ActivityType = PointsActivityType.CustomActivity,
                CustomActivityCode = "RAMADAN_QUIZ",
                CalculationUnit = PointsCalculationUnit.Fixed,
                PointsValue = 40m,
                IsActive = true,
            },
            tenant.AdminId
        );
        Assert.True(ruleOk);
        Assert.NotNull(customRule);

        var (awardOk, _, _) = await adjustmentService.AwardCustomOrProgramActivityAsync(
            tenant.InstituteId,
            new RecordCustomActivityAwardDto
            {
                StudentId = tenant.PrimaryStudentId,
                RuleId = customRule!.Id,
                Quantity = 1m,
                Description = "إجابة صحيحة في مسابقة رمضان",
            },
            tenant.AdminId
        );
        Assert.True(awardOk);

        var finalBal = await queryService.GetStudentBalanceAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId
        );
        Assert.Equal(245m, finalBal.AvailablePoints);
    }

    [Fact]
    public async Task Memorization_EnforcesMinimumQuantity_SessionAndDailyCaps_AndSupportsAyahUnit()
    {
        await using var host = await PointsTestHost.CreateInMemoryAsync();
        var tenant = await host.SeedTenantAsync();

        using var scope = host.CreateScope();
        var wirdService = scope.ServiceProvider.GetRequiredService<IWirdService>();
        var ruleService = scope.ServiceProvider.GetRequiredService<IPointsRuleService>();
        var queryService = scope.ServiceProvider.GetRequiredService<IPointsQueryService>();
        var instSettings = scope.ServiceProvider.GetRequiredService<Hafiz.Application.Interfaces.Services.IInstituteSettingsService>();

        await instSettings.UpdateAttendanceAsync(
            tenant.InstituteId,
            new Hafiz.Application.DTO.Settings.UpdateAttendanceSettingsDto { AutoMarkPresentOnWird = false },
            tenant.AdminId
        );

        // Configure per-page memorization rule with MinimumQuantity = 1, MaxPointsPerSession = 25, MaxPointsPerDay = 40
        // and deactivate bonus/milestone rules so cap math is completely isolated
        var memRules = await ruleService.GetRulesAsync(tenant.InstituteId, PointsActivityCategory.Memorization);
        foreach (var r in memRules)
        {
            if (r.ActivityType == PointsActivityType.QuranMemorization && r.CalculationUnit == PointsCalculationUnit.Page)
            {
                await ruleService.UpdateAsync(
                    tenant.InstituteId,
                    r.Id,
                    new SavePointsRuleDto
                    {
                        Id = r.Id,
                        Name = r.Name,
                        Category = r.Category,
                        ActivityType = r.ActivityType,
                        CalculationUnit = r.CalculationUnit,
                        PointsValue = 10m,
                        MinimumQuantity = 1m,
                        MaxPointsPerSession = 25m,
                        MaxPointsPerDay = 40m,
                        TriggerTiming = r.TriggerTiming,
                        IsActive = true,
                    },
                    tenant.AdminId
                );
            }
            else if (r.IsActive)
            {
                await ruleService.ToggleActiveAsync(tenant.InstituteId, r.Id, tenant.AdminId);
            }
        }

        // Enable a per-Ayah memorization rule (2 pts per Ayah)
        var (ayahRuleOk, _, _) = await ruleService.CreateAsync(
            tenant.InstituteId,
            new SavePointsRuleDto
            {
                Name = "نقاط حفظ الآيات",
                Category = PointsActivityCategory.Memorization,
                ActivityType = PointsActivityType.QuranMemorization,
                CalculationUnit = PointsCalculationUnit.Ayah,
                PointsValue = 2m,
                MinimumQuantity = 3m,
                IsActive = true,
            },
            tenant.AdminId
        );
        Assert.True(ayahRuleOk);

        var today = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);

        // 1. Below MinimumQuantity (0.5 pages < 1 page) -> 0 points
        await wirdService.AddWirdAsync(
            new AssignWirdsBatchDto
            {
                StudentId = tenant.PrimaryStudentId,
                ClassId = tenant.ClassId,
                AssignedDate = today,
                Wirds = new List<WirdAssignment>
                {
                    new() { Id = Guid.NewGuid(), Type = AssignmentType.Memorization, Amount = 0.5m, AmountUnit = WirdUnit.Pages, Status = AssignmentStatus.good },
                },
            }
        );
        Assert.Equal(0m, (await queryService.GetStudentBalanceAsync(tenant.InstituteId, tenant.PrimaryStudentId)).AvailablePoints);

        // 2. Session 1: 4 pages * 10 = 40, capped at MaxPointsPerSession = 25
        await wirdService.AddWirdAsync(
            new AssignWirdsBatchDto
            {
                StudentId = tenant.PrimaryStudentId,
                ClassId = tenant.ClassId,
                AssignedDate = today,
                Wirds = new List<WirdAssignment>
                {
                    new() { Id = Guid.NewGuid(), Type = AssignmentType.Memorization, Amount = 4m, AmountUnit = WirdUnit.Pages, Status = AssignmentStatus.good },
                },
            }
        );
        Assert.Equal(25m, (await queryService.GetStudentBalanceAsync(tenant.InstituteId, tenant.PrimaryStudentId)).AvailablePoints);

        // 3. Session 2 same day: 3 pages * 10 = 30 -> session cap 25, daily cap remaining = 40 - 25 = 15 -> total = 40
        await wirdService.AddWirdAsync(
            new AssignWirdsBatchDto
            {
                StudentId = tenant.PrimaryStudentId,
                ClassId = tenant.ClassId,
                AssignedDate = today.AddHours(2),
                Wirds = new List<WirdAssignment>
                {
                    new() { Id = Guid.NewGuid(), Type = AssignmentType.Memorization, Amount = 3m, AmountUnit = WirdUnit.Pages, Status = AssignmentStatus.good },
                },
            }
        );
        Assert.Equal(40m, (await queryService.GetStudentBalanceAsync(tenant.InstituteId, tenant.PrimaryStudentId)).AvailablePoints);

        // 4. Ayah unit: 5 Ayahs * 2 = +10 -> total = 50
        await wirdService.AddWirdAsync(
            new AssignWirdsBatchDto
            {
                StudentId = tenant.PrimaryStudentId,
                ClassId = tenant.ClassId,
                AssignedDate = today.AddHours(3),
                Wirds = new List<WirdAssignment>
                {
                    new() { Id = Guid.NewGuid(), Type = AssignmentType.Memorization, Amount = 5m, AmountUnit = WirdUnit.Ayahs, Status = AssignmentStatus.good },
                },
            }
        );
        Assert.Equal(50m, (await queryService.GetStudentBalanceAsync(tenant.InstituteId, tenant.PrimaryStudentId)).AvailablePoints);
    }
}
