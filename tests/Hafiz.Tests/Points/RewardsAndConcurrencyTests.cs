using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Hafiz.Tests.Points;

public class RewardsAndConcurrencyTests
{
    [Fact]
    public async Task RewardRedemption_DeductsAvailableOnly_AndRejectedOrCancelledRestoresResources()
    {
        await using var host = await PointsTestHost.CreateInMemoryAsync();
        var tenant = await host.SeedTenantAsync();

        using var scope = host.CreateScope();
        var adjustments = scope.ServiceProvider.GetRequiredService<IManualPointsAdjustmentService>();
        var rewardService = scope.ServiceProvider.GetRequiredService<IRewardService>();
        var redemptionService = scope.ServiceProvider.GetRequiredService<IRewardRedemptionService>();
        var query = scope.ServiceProvider.GetRequiredService<IPointsQueryService>();
        var ledgerRepo = scope.ServiceProvider.GetRequiredService<IPointsLedgerRepository>();

        // Award 100 points
        await adjustments.ApplyManualAdjustmentAsync(
            tenant.InstituteId,
            new ManualPointsAdjustmentDto { StudentId = tenant.PrimaryStudentId, Amount = 100m, Reason = "رصيد افتتاحي" },
            tenant.AdminId
        );

        // Create reward costing 60 points with stock = 2
        var (rOk, _, reward) = await rewardService.CreateAsync(
            tenant.InstituteId,
            new SaveRewardDto
            {
                Name = "مصحف تجويد فاخر",
                PointsCost = 60m,
                AvailableQuantity = 2,
                IsActive = true,
            },
            tenant.AdminId
        );
        Assert.True(rOk);

        // Student requests redemption
        var (reqOk, reqMsg, redemptionId) = await redemptionService.RequestRedemptionAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId,
            new RequestRedemptionDto { RewardId = reward!.Id, Quantity = 1 }
        );
        Assert.True(
            reqOk,
            $"RequestRedemptionAsync failed: {reqMsg}\nErrors:\n{string.Join("\n", host.LoggedErrors)}"
        );
        Assert.NotNull(redemptionId);

        // Available drops 100 -> 40, while Lifetime & Season stay 100! Stock drops 2 -> 1!
        var balAfterHold = await query.GetStudentBalanceAsync(tenant.InstituteId, tenant.PrimaryStudentId);
        Assert.Equal(40m, balAfterHold.AvailablePoints);
        Assert.Equal(100m, balAfterHold.LifetimePoints);
        Assert.Equal(100m, balAfterHold.SeasonPoints);

        var rewardAfterHold = await rewardService.GetByIdAsync(reward.Id, tenant.InstituteId);
        Assert.Equal(1, rewardAfterHold!.AvailableQuantity);

        // Admin rejects request -> restores AvailablePoints (40 -> 100) AND Stock (1 -> 2)
        var (rejOk, _) = await redemptionService.RejectAsync(
            tenant.InstituteId,
            redemptionId!.Value,
            tenant.AdminId,
            "غير متوفر حالياً في الفرع"
        );
        Assert.True(rejOk);

        // Second rejection attempt MUST fail and NOT double-refund!
        var (doubleRej, _) = await redemptionService.RejectAsync(
            tenant.InstituteId,
            redemptionId.Value,
            tenant.AdminId,
            "محاولة تكرار الرفض"
        );
        Assert.False(doubleRej);

        var balAfterReject = await query.GetStudentBalanceAsync(tenant.InstituteId, tenant.PrimaryStudentId);
        Assert.Equal(100m, balAfterReject.AvailablePoints);
        Assert.Equal(100m, balAfterReject.LifetimePoints);

        var rewardAfterReject = await rewardService.GetByIdAsync(reward.Id, tenant.InstituteId);
        Assert.Equal(2, rewardAfterReject!.AvailableQuantity);

        // Verify exact ledger SUM reconciliation
        var (life, avail, season) = await ledgerRepo.ComputeAuthoritativeLedgerTotalsAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId,
            tenant.ActiveSeasonId
        );
        Assert.Equal(100m, life);
        Assert.Equal(100m, avail);
        Assert.Equal(100m, season);
    }

    [Fact]
    public async Task ConcurrentRedemptions_CannotOverspendPointsOrOversellStock()
    {
        await using var host = await PointsTestHost.CreateFileBackedAsync();
        var tenant = await host.SeedTenantAsync();

        Guid rewardId;
        using (var setupScope = host.CreateScope())
        {
            var adjustments = setupScope.ServiceProvider.GetRequiredService<IManualPointsAdjustmentService>();
            var rewardService = setupScope.ServiceProvider.GetRequiredService<IRewardService>();

            // Give student exactly 100 points and create a reward costing 100 points with stock = 1
            await adjustments.ApplyManualAdjustmentAsync(
                tenant.InstituteId,
                new ManualPointsAdjustmentDto { StudentId = tenant.PrimaryStudentId, Amount = 100m, Reason = "رصيد اختبار التزامن" },
                tenant.AdminId
            );

            var (_, _, reward) = await rewardService.CreateAsync(
                tenant.InstituteId,
                new SaveRewardDto
                {
                    Name = "جائزة نادرة (قطعة واحدة)",
                    PointsCost = 100m,
                    AvailableQuantity = 1,
                    IsActive = true,
                },
                tenant.AdminId
            );
            rewardId = reward!.Id;
        }

        // Fire 6 simultaneous redemption requests on independent DI scopes / DB connections
        var tasks = Enumerable
            .Range(0, 6)
            .Select(_ =>
                Task.Run(async () =>
                {
                    using var reqScope = host.CreateScope();
                    var svc = reqScope.ServiceProvider.GetRequiredService<IRewardRedemptionService>();
                    return await svc.RequestRedemptionAsync(
                        tenant.InstituteId,
                        tenant.PrimaryStudentId,
                        new RequestRedemptionDto { RewardId = rewardId, Quantity = 1 }
                    );
                })
            )
            .ToArray();

        var results = await Task.WhenAll(tasks);

        // Strictly ONE request must succeed; ZERO overspending or negative stock allowed
        Assert.True(
            results.Count(r => r.Success) == 1,
            $"Expected 1 success, got {results.Count(r => r.Success)}. Messages: {string.Join(" | ", results.Select(r => r.Message))}"
        );
        Assert.Equal(5, results.Count(r => !r.Success));

        using var verifyScope = host.CreateScope();
        var query = verifyScope.ServiceProvider.GetRequiredService<IPointsQueryService>();
        var rewardSvc = verifyScope.ServiceProvider.GetRequiredService<IRewardService>();

        var finalBalance = await query.GetStudentBalanceAsync(tenant.InstituteId, tenant.PrimaryStudentId);
        var finalReward = await rewardSvc.GetByIdAsync(rewardId, tenant.InstituteId);

        Assert.Equal(0m, finalBalance.AvailablePoints);
        Assert.Equal(100m, finalBalance.LifetimePoints);
        Assert.Equal(0, finalReward!.AvailableQuantity);
    }

    [Fact]
    public async Task RewardRedemption_ApproveAndMarkRedeemed_AndStudentCancelRestoresResources()
    {
        await using var host = await PointsTestHost.CreateInMemoryAsync();
        var tenant = await host.SeedTenantAsync();

        using var scope = host.CreateScope();
        var adjustments = scope.ServiceProvider.GetRequiredService<IManualPointsAdjustmentService>();
        var rewardService = scope.ServiceProvider.GetRequiredService<IRewardService>();
        var redemptionService = scope.ServiceProvider.GetRequiredService<IRewardRedemptionService>();
        var query = scope.ServiceProvider.GetRequiredService<IPointsQueryService>();

        await adjustments.ApplyManualAdjustmentAsync(
            tenant.InstituteId,
            new ManualPointsAdjustmentDto { StudentId = tenant.PrimaryStudentId, Amount = 150m, Reason = "رصيد مكافآت" },
            tenant.AdminId
        );

        var (_, _, reward) = await rewardService.CreateAsync(
            tenant.InstituteId,
            new SaveRewardDto { Name = "كتاب تفسير", PointsCost = 50m, AvailableQuantity = 5, IsActive = true },
            tenant.AdminId
        );

        // 1. Student requests and then cancels while still Pending -> restores balance & stock
        var (req1Ok, req1Msg, red1Id) = await redemptionService.RequestRedemptionAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId,
            new RequestRedemptionDto { RewardId = reward!.Id, Quantity = 1 }
        );
        Assert.True(req1Ok, req1Msg);
        Assert.Equal(100m, (await query.GetStudentBalanceAsync(tenant.InstituteId, tenant.PrimaryStudentId)).AvailablePoints);

        var (cancelOk, cancelMsg) = await redemptionService.CancelByStudentAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId,
            red1Id!.Value
        );
        Assert.True(cancelOk, cancelMsg);

        // Second cancel MUST fail (no double refund)
        var (doubleCancel, _) = await redemptionService.CancelByStudentAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId,
            red1Id.Value
        );
        Assert.False(doubleCancel);
        Assert.Equal(150m, (await query.GetStudentBalanceAsync(tenant.InstituteId, tenant.PrimaryStudentId)).AvailablePoints);
        Assert.Equal(5, (await rewardService.GetByIdAsync(reward.Id, tenant.InstituteId))!.AvailableQuantity);

        // 2. Student requests -> Admin Approves -> Student can no longer cancel -> Admin Marks Redeemed
        var (req2Ok, _, red2Id) = await redemptionService.RequestRedemptionAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId,
            new RequestRedemptionDto { RewardId = reward.Id, Quantity = 1 }
        );
        Assert.True(req2Ok);

        var (appOk, appMsg) = await redemptionService.ApproveAsync(tenant.InstituteId, red2Id!.Value, tenant.AdminId, "تمت الموافقة");
        Assert.True(appOk, appMsg);

        var (cancelAfterApprove, _) = await redemptionService.CancelByStudentAsync(
            tenant.InstituteId,
            tenant.PrimaryStudentId,
            red2Id.Value
        );
        Assert.False(cancelAfterApprove);

        var (fulfillOk, fulfillMsg) = await redemptionService.MarkRedeemedAsync(tenant.InstituteId, red2Id.Value, tenant.AdminId, "تم التسليم");
        Assert.True(fulfillOk, fulfillMsg);

        var finalBal = await query.GetStudentBalanceAsync(tenant.InstituteId, tenant.PrimaryStudentId);
        Assert.Equal(100m, finalBal.AvailablePoints);
        Assert.Equal(150m, finalBal.LifetimePoints);
        Assert.Equal(4, (await rewardService.GetByIdAsync(reward.Id, tenant.InstituteId))!.AvailableQuantity);
    }

    [Fact]
    public async Task ConcurrentRedemptions_CannotOverspendBalance_WhenStockIsPlentiful()
    {
        await using var host = await PointsTestHost.CreateFileBackedAsync();
        var tenant = await host.SeedTenantAsync();

        Guid rewardId;
        using (var setupScope = host.CreateScope())
        {
            var adjustments = setupScope.ServiceProvider.GetRequiredService<IManualPointsAdjustmentService>();
            var rewardService = setupScope.ServiceProvider.GetRequiredService<IRewardService>();

            // Balance = 100, Stock = 10, Cost = 100 -> balance is the scarce resource
            await adjustments.ApplyManualAdjustmentAsync(
                tenant.InstituteId,
                new ManualPointsAdjustmentDto { StudentId = tenant.PrimaryStudentId, Amount = 100m, Reason = "رصيد اختبار التزامن على النقاط" },
                tenant.AdminId
            );

            var (_, _, reward) = await rewardService.CreateAsync(
                tenant.InstituteId,
                new SaveRewardDto
                {
                    Name = "قسيمة مكتبة (مخزون وفير)",
                    PointsCost = 100m,
                    AvailableQuantity = 10,
                    IsActive = true,
                },
                tenant.AdminId
            );
            rewardId = reward!.Id;
        }

        var tasks = Enumerable
            .Range(0, 6)
            .Select(_ =>
                Task.Run(async () =>
                {
                    using var reqScope = host.CreateScope();
                    var svc = reqScope.ServiceProvider.GetRequiredService<IRewardRedemptionService>();
                    return await svc.RequestRedemptionAsync(
                        tenant.InstituteId,
                        tenant.PrimaryStudentId,
                        new RequestRedemptionDto { RewardId = rewardId, Quantity = 1 }
                    );
                })
            )
            .ToArray();

        var results = await Task.WhenAll(tasks);

        Assert.Equal(1, results.Count(r => r.Success));

        using var verifyScope = host.CreateScope();
        var query = verifyScope.ServiceProvider.GetRequiredService<IPointsQueryService>();
        var rewardSvc = verifyScope.ServiceProvider.GetRequiredService<IRewardService>();

        var finalBalance = await query.GetStudentBalanceAsync(tenant.InstituteId, tenant.PrimaryStudentId);
        var finalReward = await rewardSvc.GetByIdAsync(rewardId, tenant.InstituteId);

        Assert.Equal(0m, finalBalance.AvailablePoints);
        Assert.Equal(100m, finalBalance.LifetimePoints);
        Assert.Equal(9, finalReward!.AvailableQuantity);
    }
}
