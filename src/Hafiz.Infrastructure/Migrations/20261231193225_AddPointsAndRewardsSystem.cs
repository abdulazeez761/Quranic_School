using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hafiz.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPointsAndRewardsSystem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InstitutePointsSettings",
                columns: table => new
                {
                    InstituteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Engine_IsEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Engine_AllowNegativeBalance = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Engine_ExpirationPolicy = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    Engine_ExpirationMonths = table.Column<int>(type: "int", nullable: true),
                    Engine_RoundingDecimals = table.Column<int>(type: "int", nullable: false, defaultValue: 2),
                    Season_DefaultDurationMonths = table.Column<int>(type: "int", nullable: false, defaultValue: 3),
                    Season_AutoCreateNextSeason = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Season_SeasonNamePrefix = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false, defaultValue: "الموسم"),
                    Leaderboard_IsEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Leaderboard_PublicAccessEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Leaderboard_PublicAccessToken = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Leaderboard_PublicDisplayNameMode = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Leaderboard_PublicTopCount = table.Column<int>(type: "int", nullable: false, defaultValue: 20),
                    Leaderboard_ShowAchievementsOnPublic = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstitutePointsSettings", x => x.InstituteId);
                    table.ForeignKey(
                        name: "FK_InstitutePointsSettings_Institutes_InstituteId",
                        column: x => x.InstituteId,
                        principalTable: "Institutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PointsRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstituteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Category = table.Column<int>(type: "int", nullable: false),
                    ActivityType = table.Column<int>(type: "int", nullable: false),
                    CustomActivityCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CalculationUnit = table.Column<int>(type: "int", nullable: false),
                    PointsValue = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    MinimumQuantity = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    ThresholdPeriodDays = table.Column<int>(type: "int", nullable: true),
                    RequiredQuality = table.Column<int>(type: "int", nullable: true),
                    MinimumScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    MaxPointsPerSession = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    MaxPointsPerDay = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    TriggerTiming = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EffectiveToUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PointsRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PointsRules_Institutes_InstituteId",
                        column: x => x.InstituteId,
                        principalTable: "Institutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PointsSeasons",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstituteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    StartDateUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDateUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    IsAutoGenerated = table.Column<bool>(type: "bit", nullable: false),
                    ClosedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PointsSeasons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PointsSeasons_Institutes_InstituteId",
                        column: x => x.InstituteId,
                        principalTable: "Institutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Rewards",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstituteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ImageUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    PointsCost = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    AvailableQuantity = table.Column<int>(type: "int", nullable: false),
                    TotalRedeemedCount = table.Column<int>(type: "int", nullable: false),
                    IsUnlimitedStock = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ConcurrencyStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rewards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Rewards_Institutes_InstituteId",
                        column: x => x.InstituteId,
                        principalTable: "Institutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentPointsBalances",
                columns: table => new
                {
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstituteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LifetimePoints = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    AvailablePoints = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    TotalEarnedTransactionsCount = table.Column<int>(type: "int", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConcurrencyStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentPointsBalances", x => x.StudentId);
                    table.ForeignKey(
                        name: "FK_StudentPointsBalances_Institutes_InstituteId",
                        column: x => x.InstituteId,
                        principalTable: "Institutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentPointsBalances_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentPointsTransactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstituteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SeasonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Category = table.Column<int>(type: "int", nullable: false),
                    ActivityType = table.Column<int>(type: "int", nullable: false),
                    TransactionKind = table.Column<int>(type: "int", nullable: false),
                    Points = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    LifetimeDelta = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    AvailableDelta = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    SeasonDelta = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SourceType = table.Column<int>(type: "int", nullable: false),
                    SourceEntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SourceStateSignature = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    AppliedRuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AppliedRuleNameSnapshot = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    QuantitySnapshot = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    UnitSnapshot = table.Column<int>(type: "int", nullable: true),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    IsReversed = table.Column<bool>(type: "bit", nullable: false),
                    ReversedTransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PerformedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentPointsTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentPointsTransactions_Institutes_InstituteId",
                        column: x => x.InstituteId,
                        principalTable: "Institutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentPointsTransactions_PointsRules_AppliedRuleId",
                        column: x => x.AppliedRuleId,
                        principalTable: "PointsRules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentPointsTransactions_PointsSeasons_SeasonId",
                        column: x => x.SeasonId,
                        principalTable: "PointsSeasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentPointsTransactions_StudentPointsTransactions_ReversedTransactionId",
                        column: x => x.ReversedTransactionId,
                        principalTable: "StudentPointsTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentPointsTransactions_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentPointsTransactions_Users_PerformedByUserId",
                        column: x => x.PerformedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentSeasonPoints",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstituteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SeasonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SeasonPoints = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    EarnedTransactionsCount = table.Column<int>(type: "int", nullable: false),
                    AchievementsCount = table.Column<int>(type: "int", nullable: false),
                    LastActivityAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConcurrencyStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentSeasonPoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentSeasonPoints_Institutes_InstituteId",
                        column: x => x.InstituteId,
                        principalTable: "Institutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSeasonPoints_PointsSeasons_SeasonId",
                        column: x => x.SeasonId,
                        principalTable: "PointsSeasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSeasonPoints_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RewardRedemptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstituteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RewardId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RewardNameSnapshot = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PointsCostSnapshot = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    TotalPointsDeducted = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StudentNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AdminNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    HoldTransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RefundTransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RequestedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RedeemedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FulfilledByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CancelledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConcurrencyStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RewardRedemptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RewardRedemptions_Institutes_InstituteId",
                        column: x => x.InstituteId,
                        principalTable: "Institutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RewardRedemptions_Rewards_RewardId",
                        column: x => x.RewardId,
                        principalTable: "Rewards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RewardRedemptions_StudentPointsTransactions_HoldTransactionId",
                        column: x => x.HoldTransactionId,
                        principalTable: "StudentPointsTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RewardRedemptions_StudentPointsTransactions_RefundTransactionId",
                        column: x => x.RefundTransactionId,
                        principalTable: "StudentPointsTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RewardRedemptions_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RewardRedemptions_Users_FulfilledByUserId",
                        column: x => x.FulfilledByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RewardRedemptions_Users_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InstitutePointsSettings_PublicAccessToken",
                table: "InstitutePointsSettings",
                column: "Leaderboard_PublicAccessToken",
                unique: true,
                filter: "[Leaderboard_PublicAccessToken] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PointsRules_Institute_ActivityType_Active",
                table: "PointsRules",
                columns: new[] { "InstituteId", "ActivityType", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_PointsRules_Institute_Category_Active",
                table: "PointsRules",
                columns: new[] { "InstituteId", "Category", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_PointsSeasons_Institute_DateRange",
                table: "PointsSeasons",
                columns: new[] { "InstituteId", "StartDateUtc", "EndDateUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PointsSeasons_Institute_SingleActive",
                table: "PointsSeasons",
                columns: new[] { "InstituteId", "Status" },
                unique: true,
                filter: "[IsDeleted] = 0 AND [Status] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_RewardRedemptions_FulfilledByUserId",
                table: "RewardRedemptions",
                column: "FulfilledByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RewardRedemptions_HoldTransactionId",
                table: "RewardRedemptions",
                column: "HoldTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_RewardRedemptions_Institute_Status_Date",
                table: "RewardRedemptions",
                columns: new[] { "InstituteId", "Status", "RequestedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_RewardRedemptions_RefundTransactionId",
                table: "RewardRedemptions",
                column: "RefundTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_RewardRedemptions_ReviewedByUserId",
                table: "RewardRedemptions",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RewardRedemptions_RewardId",
                table: "RewardRedemptions",
                column: "RewardId");

            migrationBuilder.CreateIndex(
                name: "IX_RewardRedemptions_Student_Date",
                table: "RewardRedemptions",
                columns: new[] { "StudentId", "RequestedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Rewards_Institute_Active_Order",
                table: "Rewards",
                columns: new[] { "InstituteId", "IsActive", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentPointsBalances_Institute_Available",
                table: "StudentPointsBalances",
                columns: new[] { "InstituteId", "AvailablePoints" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentPointsTransactions_ActiveSourceRuleUnique",
                table: "StudentPointsTransactions",
                columns: new[] { "InstituteId", "StudentId", "SourceType", "SourceEntityId", "ActivityType", "AppliedRuleId" },
                unique: true,
                filter: "[IsReversed] = 0 AND [SourceEntityId] IS NOT NULL AND [TransactionKind] IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_StudentPointsTransactions_AppliedRuleId",
                table: "StudentPointsTransactions",
                column: "AppliedRuleId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentPointsTransactions_DailyCapLookup",
                table: "StudentPointsTransactions",
                columns: new[] { "InstituteId", "StudentId", "AppliedRuleId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentPointsTransactions_IdempotencyKey",
                table: "StudentPointsTransactions",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentPointsTransactions_Institute_Student_Created",
                table: "StudentPointsTransactions",
                columns: new[] { "InstituteId", "StudentId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentPointsTransactions_PerformedByUserId",
                table: "StudentPointsTransactions",
                column: "PerformedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentPointsTransactions_ReversedTransactionId",
                table: "StudentPointsTransactions",
                column: "ReversedTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentPointsTransactions_Season_Category_Student",
                table: "StudentPointsTransactions",
                columns: new[] { "InstituteId", "SeasonId", "Category", "StudentId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentPointsTransactions_SeasonId",
                table: "StudentPointsTransactions",
                column: "SeasonId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentPointsTransactions_SourceLookup",
                table: "StudentPointsTransactions",
                columns: new[] { "InstituteId", "SourceType", "SourceEntityId", "IsReversed" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentPointsTransactions_StudentId",
                table: "StudentPointsTransactions",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSeasonPoints_LeaderboardOrder",
                table: "StudentSeasonPoints",
                columns: new[] { "InstituteId", "SeasonId", "SeasonPoints", "EarnedTransactionsCount", "LastActivityAtUtc", "StudentId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentSeasonPoints_Season_Student",
                table: "StudentSeasonPoints",
                columns: new[] { "SeasonId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentSeasonPoints_StudentId",
                table: "StudentSeasonPoints",
                column: "StudentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InstitutePointsSettings");

            migrationBuilder.DropTable(
                name: "RewardRedemptions");

            migrationBuilder.DropTable(
                name: "StudentPointsBalances");

            migrationBuilder.DropTable(
                name: "StudentSeasonPoints");

            migrationBuilder.DropTable(
                name: "Rewards");

            migrationBuilder.DropTable(
                name: "StudentPointsTransactions");

            migrationBuilder.DropTable(
                name: "PointsRules");

            migrationBuilder.DropTable(
                name: "PointsSeasons");
        }
    }
}
