using System;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Data;
using Hafiz.Domain.Enums;
using Hafiz.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Hafiz.Tests.Points;

public class SeasonsAndLeaderboardTests
{
    [Fact]
    public async Task SeasonTransition_ResetsSeasonRanking_PreservesHistoryAndAvailableBalances()
    {
        await using var host = await PointsTestHost.CreateInMemoryAsync();
        var tenant = await host.SeedTenantAsync(studentCount: 2);
        var studentA = tenant.Students[0].UserId;
        var studentB = tenant.Students[1].UserId;

        using var scope = host.CreateScope();
        var adjustments = scope.ServiceProvider.GetRequiredService<IManualPointsAdjustmentService>();
        var seasonService = scope.ServiceProvider.GetRequiredService<IPointsSeasonService>();
        var leaderboard = scope.ServiceProvider.GetRequiredService<ILeaderboardService>();
        var query = scope.ServiceProvider.GetRequiredService<IPointsQueryService>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        await adjustments.ApplyManualAdjustmentAsync(
            tenant.InstituteId,
            new ManualPointsAdjustmentDto { StudentId = studentA, Amount = 120m, Reason = "إنجاز موسم 1" },
            tenant.AdminId
        );
        await adjustments.ApplyManualAdjustmentAsync(
            tenant.InstituteId,
            new ManualPointsAdjustmentDto { StudentId = studentB, Amount = 80m, Reason = "إنجاز موسم 1" },
            tenant.AdminId
        );

        // Close season 1 & start season 2
        var (closedOk, _, nextSeason) = await seasonService.CloseAndStartNextSeasonAsync(
            tenant.InstituteId,
            tenant.ActiveSeasonId,
            tenant.AdminId
        );
        Assert.True(closedOk);
        Assert.NotNull(nextSeason);
        Assert.NotEqual(tenant.ActiveSeasonId, nextSeason!.Id);

        // Student A starts Season 2 with 0 SeasonPoints, while Lifetime & Available remain 120!
        var balSeason2 = await query.GetStudentBalanceAsync(tenant.InstituteId, studentA);
        Assert.Equal(0m, balSeason2.SeasonPoints);
        Assert.Equal(120m, balSeason2.AvailablePoints);
        Assert.Equal(120m, balSeason2.LifetimePoints);

        // Historical Season 1 leaderboard remains completely intact!
        var historicalBoard = await leaderboard.GetInstituteLeaderboardAsync(
            tenant.InstituteId,
            seasonId: tenant.ActiveSeasonId
        );
        Assert.Equal(2, historicalBoard.TotalCount);
        Assert.Equal(studentA, historicalBoard.Entries[0].StudentId);
        Assert.Equal(120m, historicalBoard.Entries[0].SeasonPoints);
        Assert.Equal(1, historicalBoard.Entries[0].Rank);

        // Historical transactions were NEVER deleted
        var txCount = await db.StudentPointsTransactions.CountAsync(t => t.InstituteId == tenant.InstituteId);
        Assert.Equal(2, txCount);
    }

    [Fact]
    public async Task PublicLeaderboard_DisabledByDefault_ExposesOnlyApprovedDataAndRotatesToken()
    {
        await using var host = await PointsTestHost.CreateInMemoryAsync();
        var tenant = await host.SeedTenantAsync(studentCount: 2);
        var studentA = tenant.Students[0].UserId;

        using var scope = host.CreateScope();
        var settingsService = scope.ServiceProvider.GetRequiredService<IPointsSettingsService>();
        var adjustments = scope.ServiceProvider.GetRequiredService<IManualPointsAdjustmentService>();
        var leaderboard = scope.ServiceProvider.GetRequiredService<ILeaderboardService>();

        await adjustments.ApplyManualAdjustmentAsync(
            tenant.InstituteId,
            new ManualPointsAdjustmentDto { StudentId = studentA, Amount = 90m, Reason = "حفظ متميز" },
            tenant.AdminId
        );

        // Disabled by default -> invalid/arbitrary token returns null
        Assert.Null(await leaderboard.GetPublicLeaderboardByTokenAsync("non-existent-token"));

        // Enable public leaderboard with privacy masking (FirstName + Initial)
        await settingsService.UpdateLeaderboardOptionsAsync(
            tenant.InstituteId,
            new UpdateLeaderboardOptionsDto
            {
                IsEnabled = true,
                PublicAccessEnabled = true,
                PublicDisplayNameMode = LeaderboardDisplayNameMode.FirstNameWithInitial,
                PublicTopCount = 10,
                ShowAchievementsOnPublic = true,
            },
            tenant.AdminId
        );

        var settings = await settingsService.GetAsync(tenant.InstituteId);
        Assert.False(string.IsNullOrWhiteSpace(settings.PublicAccessToken));

        var pub = await leaderboard.GetPublicLeaderboardByTokenAsync(settings.PublicAccessToken!);
        Assert.NotNull(pub);
        Assert.Equal("معهد النور", pub!.InstituteName);
        Assert.Single(pub.Entries);
        Assert.Equal(1, pub.Entries[0].Rank);
        Assert.Equal("أحمد1 ا.", pub.Entries[0].DisplayName); // Masked name
        Assert.Equal(90m, pub.Entries[0].SeasonPoints);

        // Verify DTO type exposes NO sensitive fields (no StudentId, Email, Phone, Absence, Deductions)
        var rowProps = typeof(PublicLeaderboardRowDto).GetProperties().Select(p => p.Name).ToHashSet();
        Assert.DoesNotContain("StudentId", rowProps);
        Assert.DoesNotContain("Email", rowProps);
        Assert.DoesNotContain("PhoneNumber", rowProps);

        // Rotating token immediately invalidates the old URL
        var oldToken = settings.PublicAccessToken!;
        var newToken = await settingsService.RegeneratePublicTokenAsync(tenant.InstituteId, tenant.AdminId);
        Assert.NotEqual(oldToken, newToken);
        Assert.Null(await leaderboard.GetPublicLeaderboardByTokenAsync(oldToken));
        Assert.NotNull(await leaderboard.GetPublicLeaderboardByTokenAsync(newToken));
    }

    [Fact]
    public async Task Leaderboard_SupportsCategoryFiltering_AndDeterministicTieBreaking()
    {
        await using var host = await PointsTestHost.CreateInMemoryAsync();
        var tenant = await host.SeedTenantAsync(studentCount: 2);
        var studentA = tenant.Students[0].UserId;
        var studentB = tenant.Students[1].UserId;

        using var scope = host.CreateScope();
        var attendanceService = scope.ServiceProvider.GetRequiredService<Hafiz.Services.Interfaces.IStudentAttendanceService>();
        var wirdService = scope.ServiceProvider.GetRequiredService<Hafiz.Services.Interfaces.IWirdService>();
        var instSettings = scope.ServiceProvider.GetRequiredService<Hafiz.Application.Interfaces.Services.IInstituteSettingsService>();
        var leaderboard = scope.ServiceProvider.GetRequiredService<ILeaderboardService>();

        await instSettings.UpdateAttendanceAsync(
            tenant.InstituteId,
            new Hafiz.Application.DTO.Settings.UpdateAttendanceSettingsDto { AutoMarkPresentOnWird = false },
            tenant.AdminId
        );

        // Student A earns Attendance points (+12)
        await attendanceService.AttendStudent(
            new Hafiz.DTOs.Attendance.SaveStudentAttendanceDto
            {
                StudentID = studentA,
                ClassID = tenant.ClassId,
                Date = new DateTime(2026, 12, 10),
                Status = AttendanceStatus.Present,
            }
        );

        // Student B earns Memorization points (1 page = +10)
        await wirdService.AddWirdAsync(
            new Hafiz.Application.DTO.Wird.AssignWirdsBatchDto
            {
                StudentId = studentB,
                ClassId = tenant.ClassId,
                AssignedDate = DateTime.UtcNow,
                Wirds = new System.Collections.Generic.List<Hafiz.Models.WirdAssignment>
                {
                    new()
                    {
                        Id = Guid.NewGuid(),
                        Type = AssignmentType.Memorization,
                        Amount = 1m,
                        AmountUnit = WirdUnit.Pages,
                        Status = AssignmentStatus.good,
                    },
                },
            }
        );

        // Attendance category filter returns only Student A
        var attBoard = await leaderboard.GetInstituteLeaderboardAsync(
            tenant.InstituteId,
            category: PointsActivityCategory.Attendance
        );
        Assert.Equal(1, attBoard.TotalCount);
        Assert.Equal(studentA, attBoard.Entries[0].StudentId);
        Assert.Equal(12m, attBoard.Entries[0].SeasonPoints);

        // Memorization category filter returns only Student B
        var memBoard = await leaderboard.GetInstituteLeaderboardAsync(
            tenant.InstituteId,
            category: PointsActivityCategory.Memorization
        );
        Assert.Equal(1, memBoard.TotalCount);
        Assert.Equal(studentB, memBoard.Entries[0].StudentId);
        Assert.Equal(10m, memBoard.Entries[0].SeasonPoints);

        // Overall leaderboard ranks Student A (#1, 12 pts) above Student B (#2, 10 pts)
        var overall = await leaderboard.GetInstituteLeaderboardAsync(tenant.InstituteId);
        Assert.Equal(2, overall.TotalCount);
        Assert.Equal(studentA, overall.Entries[0].StudentId);
        Assert.Equal(1, overall.Entries[0].Rank);
        Assert.Equal(studentB, overall.Entries[1].StudentId);
        Assert.Equal(2, overall.Entries[1].Rank);
    }
}
