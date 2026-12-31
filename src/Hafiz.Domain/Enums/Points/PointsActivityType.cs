namespace Hafiz.Domain.Enums;

/// <summary>
/// Specific activity type evaluated by the points engine.
/// Extensible via CustomActivity + PointsRule.CustomActivityCode without requiring code changes.
/// </summary>
public enum PointsActivityType
{
    // Attendance (100-199)
    AttendancePresent = 101,
    AttendanceOnTimeBonus = 102,
    AttendanceLate = 103,
    AttendanceUnexcusedAbsence = 104,
    AttendanceExcusedAbsence = 105,
    AttendanceFullWeekBonus = 106,
    AttendanceConsecutiveStreakBonus = 107,

    // Quran Memorization (200-299)
    QuranMemorization = 201,
    QuranMemorizationQualityBonus = 202,
    QuranMemorizationMilestoneBonus = 203,

    // Quran Revision (300-349)
    QuranRevision = 301,
    QuranRevisionQualityBonus = 302,
    QuranRevisionCompletionBonus = 303,

    // Quran Tajwid / Recitation (350-399)
    QuranTajwid = 351,

    // Scientific Programs & Matun (400-499)
    ScientificLessonAttended = 401,
    ScientificLessonCompleted = 402,
    MatnMemorized = 403,
    MatnRevised = 404,
    MatnFullMemorizationCompleted = 405,
    ExamPassed = 406,
    ScientificProgramCompleted = 407,

    // Sanad & Ijaza (500-599)
    SanadSessionAccepted = 501,
    SanadEvaluationPassed = 502,
    SanadGranted = 503,

    // Competitions (600-699)
    CompetitionParticipation = 601,
    CompetitionWin = 602,

    // Extensible / Custom (700-799)
    CustomActivity = 701,

    // Manual & Rewards (800-999)
    ManualAdjustment = 801,
    RewardRedemption = 901,
}
