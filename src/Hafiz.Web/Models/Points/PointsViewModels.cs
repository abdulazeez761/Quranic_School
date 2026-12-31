using System;
using System.Collections.Generic;
using Hafiz.Application.Common;
using Hafiz.Application.DTO.Points;
using Hafiz.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Hafiz.Web.Models.Points;

public class AdminPointsDashboardViewModel
{
    public PointsDashboardSummaryDto Summary { get; set; } = new();
    public List<LeaderboardEntryDto> TopStudents { get; set; } = new();
    public PointsSettingsSnapshot? Settings { get; set; }
    public string? PublicLeaderboardFullUrl { get; set; }
}

public class AdminPointsSettingsViewModel
{
    public UpdatePointsEngineOptionsDto Engine { get; set; } = new();
    public UpdatePointsSeasonOptionsDto Season { get; set; } = new();
    public UpdateLeaderboardOptionsDto Leaderboard { get; set; } = new();
    public string? PublicLeaderboardFullUrl { get; set; }
    public PointsActivityCategory? SelectedCategory { get; set; }
    public List<PointsRuleDto> Rules { get; set; } = new();
    public DateTime UpdatedAtUtc { get; set; }
}

public class AdminPointsAdjustmentViewModel
{
    public ManualPointsAdjustmentDto ManualAdjustment { get; set; } = new();
    public RecordCustomActivityAwardDto CustomAward { get; set; } = new();
    public List<SelectListItem> Students { get; set; } = new();
    public List<SelectListItem> CustomAndProgramRules { get; set; } = new();
    public List<StudentPointsTransactionDto> RecentManualTransactions { get; set; } = new();
}

public class AdminTransactionsViewModel
{
    public PointsTransactionFilterDto Filter { get; set; } = new();
    public PagedResult<StudentPointsTransactionDto> Page { get; set; } = new();
    public List<SelectListItem> Students { get; set; } = new();
    public List<SelectListItem> Seasons { get; set; } = new();
}

public class AdminSeasonsViewModel
{
    public List<PointsSeasonDto> Seasons { get; set; } = new();
    public CreatePointsSeasonDto NewSeason { get; set; } = new();
    public UpdatePointsSeasonOptionsDto SeasonOptions { get; set; } = new();
    public UpdateLeaderboardOptionsDto LeaderboardOptions { get; set; } = new();
    public string? PublicLeaderboardFullUrl { get; set; }
}

public class SaveRewardFormViewModel
{
    public SaveRewardDto Reward { get; set; } = new();
    public IFormFile? ImageFile { get; set; }
}

public class StudentPointsPortalViewModel
{
    public bool IsPointsSystemEnabled { get; set; } = true;
    public StudentPointsBalanceDto Balance { get; set; } = new();
    public PagedResult<StudentPointsTransactionDto> Transactions { get; set; } = new();
    public List<RewardDto> AvailableRewards { get; set; } = new();
    public PagedResult<RewardRedemptionDto> Redemptions { get; set; } = new();
    public string ActiveTab { get; set; } = "overview";
}
