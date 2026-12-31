using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Areas.Admin.Controllers;
using Hafiz.Web.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Hafiz.Tests.Points;

public class SecurityAndTenantIsolationTests
{
    [Fact]
    public async Task TenantIsolation_PreventsCrossInstituteModificationsAndRedemptions()
    {
        await using var host = await PointsTestHost.CreateInMemoryAsync();
        var instituteA = await host.SeedTenantAsync("مركز الأندلس");
        var instituteB = await host.SeedTenantAsync("مركز الفرقان");

        using var scope = host.CreateScope();
        var adjustments = scope.ServiceProvider.GetRequiredService<IManualPointsAdjustmentService>();
        var ruleService = scope.ServiceProvider.GetRequiredService<IPointsRuleService>();
        var rewardService = scope.ServiceProvider.GetRequiredService<IRewardService>();
        var redemptionService = scope.ServiceProvider.GetRequiredService<IRewardRedemptionService>();
        var leaderboard = scope.ServiceProvider.GetRequiredService<ILeaderboardService>();

        // Institute B admin tries to manually credit Institute A's student -> MUST FAIL
        var crossAdjust = await adjustments.ApplyManualAdjustmentAsync(
            instituteB.InstituteId,
            new ManualPointsAdjustmentDto
            {
                StudentId = instituteA.PrimaryStudentId,
                Amount = 500m,
                Reason = "محاولة اختراق بين المراكز",
            },
            instituteB.AdminId
        );
        Assert.False(crossAdjust.Success);

        // Give Institute A student points & create Institute A reward
        await adjustments.ApplyManualAdjustmentAsync(
            instituteA.InstituteId,
            new ManualPointsAdjustmentDto
            {
                StudentId = instituteA.PrimaryStudentId,
                Amount = 100m,
                Reason = "رصيد",
            },
            instituteA.AdminId
        );

        var (_, _, rewardA) = await rewardService.CreateAsync(
            instituteA.InstituteId,
            new SaveRewardDto { Name = "مكافأة مركز أ", PointsCost = 50m, AvailableQuantity = 5, IsActive = true },
            instituteA.AdminId
        );

        // Institute B admin cannot view, toggle, or delete Institute A's reward
        Assert.Null(await rewardService.GetByIdAsync(rewardA!.Id, instituteB.InstituteId));
        var crossDelete = await rewardService.DeleteAsync(instituteB.InstituteId, rewardA.Id, instituteB.AdminId);
        Assert.False(crossDelete.Success);

        // Institute B student cannot redeem Institute A's reward
        var crossRedeem = await redemptionService.RequestRedemptionAsync(
            instituteB.InstituteId,
            instituteB.PrimaryStudentId,
            new RequestRedemptionDto { RewardId = rewardA.Id, Quantity = 1 }
        );
        Assert.False(crossRedeem.Success);

        // Institute B admin cannot edit Institute A's rules
        var rulesA = await ruleService.GetRulesAsync(instituteA.InstituteId);
        var crossToggle = await ruleService.ToggleActiveAsync(
            instituteB.InstituteId,
            rulesA.First().Id,
            instituteB.AdminId
        );
        Assert.False(crossToggle.Success);

        // Institute B leaderboard never leaks Institute A's students
        var boardB = await leaderboard.GetInstituteLeaderboardAsync(instituteB.InstituteId);
        Assert.DoesNotContain(boardB.Entries, e => e.StudentId == instituteA.PrimaryStudentId);
    }

    [Fact]
    public void AuthorizationPolicies_StrictlyRestrictAdminStudentAndPublicControllers()
    {
        // Admin controllers MUST require Role = Admin (Teachers/Students/Parents cannot modify rules, rewards, or balances)
        var adminControllers = new[]
        {
            typeof(PointsController),
            typeof(PointsSettingsController),
            typeof(PointsSeasonsController),
            typeof(RewardsController),
            typeof(RedemptionsController),
        };

        foreach (var ctrl in adminControllers)
        {
            var auth = ctrl.GetCustomAttribute<AuthorizeAttribute>();
            Assert.NotNull(auth);
            Assert.Equal("Admin", auth!.Roles);
        }

        // Student Points controller MUST require Role = Student
        var studentAuth = typeof(Hafiz.Areas.Student.Controllers.PointsController)
            .GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(studentAuth);
        Assert.Equal("Student", studentAuth!.Roles);

        // Authenticated Leaderboard controller MUST allow authenticated institute roles only
        var lbAuth = typeof(LeaderboardController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(lbAuth);
        Assert.Contains("Admin", lbAuth!.Roles!);
        Assert.Contains("Teacher", lbAuth.Roles!);
        Assert.Contains("Student", lbAuth.Roles!);
        Assert.Contains("Parent", lbAuth.Roles!);

        // Public Leaderboard controller MUST be explicitly AllowAnonymous & expose ONLY HTTP GET read-only endpoint
        var pubAnon = typeof(PublicLeaderboardController).GetCustomAttribute<AllowAnonymousAttribute>();
        Assert.NotNull(pubAnon);
        var publicMutationActions = typeof(PublicLeaderboardController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m =>
                m.GetCustomAttribute<Microsoft.AspNetCore.Mvc.HttpPostAttribute>() != null
                || m.GetCustomAttribute<Microsoft.AspNetCore.Mvc.HttpPutAttribute>() != null
                || m.GetCustomAttribute<Microsoft.AspNetCore.Mvc.HttpDeleteAttribute>() != null
            )
            .ToList();
        Assert.Empty(publicMutationActions);
    }
}
