namespace Hafiz.Domain.Enums;

/// <summary>
/// Unit used to measure activity quantity when calculating points.
/// </summary>
public enum PointsCalculationUnit
{
    Fixed = 0,
    Page = 1,
    Juz = 2,
    Ayah = 3,
    Verse = 4,
    Line = 5,
    Chapter = 6,
    Hadith = 7,
    Session = 8,
}

/// <summary>
/// Controls when a points rule triggers relative to an activity's lifecycle.
/// </summary>
public enum PointsAwardTrigger
{
    OnActivityRecorded = 1,
    OnActivityCompleted = 2,
    OnEvaluationPassed = 3,
}

/// <summary>
/// Accounting classification of a ledger transaction.
/// </summary>
public enum PointsTransactionKind
{
    ActivityAward = 1,
    ActivityDeduction = 2,
    ManualCredit = 3,
    ManualDebit = 4,
    RedemptionHold = 5,
    RedemptionRefund = 6,
    Reversal = 7,
}

/// <summary>
/// Source domain entity type that originated a points transaction.
/// </summary>
public enum PointsSourceType
{
    StudentAttendance = 1,
    WirdAssignment = 2,
    MatnAssignment = 3,
    StudentMatnProgress = 4,
    SanadSession = 5,
    SanadEvaluation = 6,
    StudentSanad = 7,
    ManualAdjustment = 8,
    RewardRedemption = 9,
    CustomActivity = 10,
}

/// <summary>
/// Lifecycle status of a competition season.
/// </summary>
public enum PointsSeasonStatus
{
    Upcoming = 0,
    Active = 1,
    Closed = 2,
}

/// <summary>
/// Lifecycle status of a student's reward redemption request.
/// </summary>
public enum RewardRedemptionStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Redeemed = 4,
    Cancelled = 5,
}

/// <summary>
/// Controls how student display names appear on a public read-only leaderboard.
/// </summary>
public enum LeaderboardDisplayNameMode
{
    FullName = 1,
    FirstNameWithInitial = 2,
}

/// <summary>
/// Reward points expiration policy, intentionally decoupled from competition season resets.
/// </summary>
public enum PointsExpirationPolicy
{
    NeverExpire = 0,
    ExpireAfterMonths = 1,
}
