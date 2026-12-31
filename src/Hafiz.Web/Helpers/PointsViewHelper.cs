using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Web.Helpers;

/// <summary>
/// Presentation-only localization and badge helpers for Points &amp; Rewards Razor views.
/// </summary>
public static class PointsViewHelper
{
    public static string CategoryLabel(PointsActivityCategory category, bool isArabic = true) =>
        (category, isArabic) switch
        {
            (PointsActivityCategory.Attendance, true) => "الحضور والانضباط",
            (PointsActivityCategory.Attendance, false) => "Attendance",
            (PointsActivityCategory.Memorization, true) => "الحفظ الجديد",
            (PointsActivityCategory.Memorization, false) => "Memorization",
            (PointsActivityCategory.Revision, true) => "المراجعة",
            (PointsActivityCategory.Revision, false) => "Revision",
            (PointsActivityCategory.Tajwid, true) => "التلاوة والتجويد",
            (PointsActivityCategory.Tajwid, false) => "Tajwid",
            (PointsActivityCategory.ScientificProgram, true) => "البرامج العلمية والمتون",
            (PointsActivityCategory.ScientificProgram, false) => "Scientific Programs",
            (PointsActivityCategory.Sanad, true) => "الإسناد والإجازة",
            (PointsActivityCategory.Sanad, false) => "Sanad & Ijaza",
            (PointsActivityCategory.Competition, true) => "المسابقات",
            (PointsActivityCategory.Competition, false) => "Competitions",
            (PointsActivityCategory.CustomActivity, true) => "أنشطة مخصصة",
            (PointsActivityCategory.CustomActivity, false) => "Custom Activities",
            (PointsActivityCategory.Manual, true) => "تعديل إداري",
            (PointsActivityCategory.Manual, false) => "Manual Adjustment",
            (PointsActivityCategory.Reward, true) => "المكافآت",
            (PointsActivityCategory.Reward, false) => "Rewards",
            _ => category.ToString(),
        };

    public static string CategoryIcon(PointsActivityCategory category) =>
        category switch
        {
            PointsActivityCategory.Attendance => "bx-calendar-check",
            PointsActivityCategory.Memorization => "bx-book-heart",
            PointsActivityCategory.Revision => "bx-revision",
            PointsActivityCategory.Tajwid => "bx-microphone",
            PointsActivityCategory.ScientificProgram => "bx-library",
            PointsActivityCategory.Sanad => "bx-award",
            PointsActivityCategory.Competition => "bx-trophy",
            PointsActivityCategory.CustomActivity => "bx-star",
            PointsActivityCategory.Manual => "bx-slider-alt",
            PointsActivityCategory.Reward => "bx-gift",
            _ => "bx-coin-stack",
        };

    public static string ActivityTypeLabel(PointsActivityType type, bool isArabic = true) =>
        (type, isArabic) switch
        {
            (PointsActivityType.AttendancePresent, true) => "حضور جلسة",
            (PointsActivityType.AttendanceOnTimeBonus, true) => "مكافأة الالتزام بالوقت",
            (PointsActivityType.AttendanceLate, true) => "حضور متأخر / خصم تأخير",
            (PointsActivityType.AttendanceUnexcusedAbsence, true) => "غياب بدون عذر",
            (PointsActivityType.AttendanceExcusedAbsence, true) => "غياب بعذر",
            (PointsActivityType.AttendanceFullWeekBonus, true) => "مكافأة أسبوع حضور كامل",
            (PointsActivityType.AttendanceConsecutiveStreakBonus, true) => "مكافأة حضور متواصل",
            (PointsActivityType.QuranMemorization, true) => "حفظ القرآن الكريم",
            (PointsActivityType.QuranMemorizationQualityBonus, true) => "مكافأة إتقان الحفظ",
            (PointsActivityType.QuranMemorizationMilestoneBonus, true) => "مكافأة إنجاز حفظ مكثف",
            (PointsActivityType.QuranRevision, true) => "مراجعة القرآن الكريم",
            (PointsActivityType.QuranRevisionQualityBonus, true) => "مكافأة جودة المراجعة",
            (PointsActivityType.QuranRevisionCompletionBonus, true) => "مكافأة إتمام مراجعة",
            (PointsActivityType.QuranTajwid, true) => "تلاوة وتجويد",
            (PointsActivityType.ScientificLessonAttended, true) => "حضور درس علمي / مدارسة",
            (PointsActivityType.ScientificLessonCompleted, true) => "إتمام دراسة متن / درس",
            (PointsActivityType.MatnMemorized, true) => "حفظ متن علمي",
            (PointsActivityType.MatnRevised, true) => "مراجعة متن علمي",
            (PointsActivityType.MatnFullMemorizationCompleted, true) => "إتمام حفظ متن كامل",
            (PointsActivityType.ExamPassed, true) => "اجتياز اختبار",
            (PointsActivityType.ScientificProgramCompleted, true) => "إتمام برنامج علمي",
            (PointsActivityType.SanadSessionAccepted, true) => "جلسة عرض سند مقبولة",
            (PointsActivityType.SanadEvaluationPassed, true) => "اجتياز اختبار سند",
            (PointsActivityType.SanadGranted, true) => "منح الإجازة / السند",
            (PointsActivityType.CompetitionParticipation, true) => "المشاركة في مسابقة",
            (PointsActivityType.CompetitionWin, true) => "الفوز في مسابقة",
            (PointsActivityType.CustomActivity, true) => "نشاط مخصص",
            (PointsActivityType.ManualAdjustment, true) => "تعديل يدوي",
            (PointsActivityType.RewardRedemption, true) => "استبدال مكافأة",
            _ => type.ToString(),
        };

    public static string UnitLabel(PointsCalculationUnit unit, bool isArabic = true) =>
        (unit, isArabic) switch
        {
            (PointsCalculationUnit.Fixed, true) => "ثابت لكل مرة",
            (PointsCalculationUnit.Fixed, false) => "Fixed",
            (PointsCalculationUnit.Page, true) => "لكل صفحة",
            (PointsCalculationUnit.Page, false) => "Per Page",
            (PointsCalculationUnit.Juz, true) => "لكل جزء",
            (PointsCalculationUnit.Juz, false) => "Per Juz",
            (PointsCalculationUnit.Ayah, true) => "لكل آية",
            (PointsCalculationUnit.Ayah, false) => "Per Ayah",
            (PointsCalculationUnit.Verse, true) => "لكل بيت",
            (PointsCalculationUnit.Verse, false) => "Per Verse",
            (PointsCalculationUnit.Line, true) => "لكل سطر",
            (PointsCalculationUnit.Line, false) => "Per Line",
            (PointsCalculationUnit.Chapter, true) => "لكل باب/درس",
            (PointsCalculationUnit.Chapter, false) => "Per Chapter",
            (PointsCalculationUnit.Hadith, true) => "لكل حديث",
            (PointsCalculationUnit.Hadith, false) => "Per Hadith",
            (PointsCalculationUnit.Session, true) => "جلسات متتالية",
            (PointsCalculationUnit.Session, false) => "Consecutive Sessions",
            _ => unit.ToString(),
        };

    public static string TriggerLabel(PointsAwardTrigger trigger, bool isArabic = true) =>
        (trigger, isArabic) switch
        {
            (PointsAwardTrigger.OnActivityRecorded, true) => "عند التسجيل مباشرة",
            (PointsAwardTrigger.OnActivityRecorded, false) => "On Recorded",
            (PointsAwardTrigger.OnActivityCompleted, true) => "عند الإتمام والتقييم",
            (PointsAwardTrigger.OnActivityCompleted, false) => "On Completed",
            (PointsAwardTrigger.OnEvaluationPassed, true) => "عند اجتياز التقييم/الاختبار",
            (PointsAwardTrigger.OnEvaluationPassed, false) => "On Passed",
            _ => trigger.ToString(),
        };

    public static string QualityLabel(AssignmentStatus? quality, bool isArabic = true) =>
        (quality, isArabic) switch
        {
            (null, true) => "الكل",
            (null, false) => "Any",
            (AssignmentStatus.excellent, true) => "ممتاز",
            (AssignmentStatus.veryGood, true) => "جيد جداً",
            (AssignmentStatus.good, true) => "جيد",
            (AssignmentStatus.fair, true) => "مقبول",
            (AssignmentStatus.poor, true) => "ضعيف",
            (AssignmentStatus.notSet, true) => "غير مقيّم",
            _ => quality.ToString() ?? string.Empty,
        };

    public static string TransactionKindLabel(PointsTransactionKind kind, bool isArabic = true) =>
        (kind, isArabic) switch
        {
            (PointsTransactionKind.ActivityAward, true) => "مكافأة نشاط",
            (PointsTransactionKind.ActivityAward, false) => "Activity Award",
            (PointsTransactionKind.ActivityDeduction, true) => "خصم نشاط",
            (PointsTransactionKind.ActivityDeduction, false) => "Activity Deduction",
            (PointsTransactionKind.ManualCredit, true) => "إضافة إدارية",
            (PointsTransactionKind.ManualCredit, false) => "Manual Credit",
            (PointsTransactionKind.ManualDebit, true) => "خصم إداري",
            (PointsTransactionKind.ManualDebit, false) => "Manual Debit",
            (PointsTransactionKind.RedemptionHold, true) => "استبدال مكافأة",
            (PointsTransactionKind.RedemptionHold, false) => "Reward Redemption",
            (PointsTransactionKind.RedemptionRefund, true) => "استرداد نقاط",
            (PointsTransactionKind.RedemptionRefund, false) => "Redemption Refund",
            (PointsTransactionKind.Reversal, true) => "عكس قيد",
            (PointsTransactionKind.Reversal, false) => "Reversal",
            _ => kind.ToString(),
        };

    public static string RedemptionStatusLabel(RewardRedemptionStatus status, bool isArabic = true) =>
        (status, isArabic) switch
        {
            (RewardRedemptionStatus.Pending, true) => "قيد الانتظار",
            (RewardRedemptionStatus.Pending, false) => "Pending",
            (RewardRedemptionStatus.Approved, true) => "تمت الموافقة",
            (RewardRedemptionStatus.Approved, false) => "Approved",
            (RewardRedemptionStatus.Redeemed, true) => "تم التسليم",
            (RewardRedemptionStatus.Redeemed, false) => "Redeemed",
            (RewardRedemptionStatus.Rejected, true) => "مرفوض",
            (RewardRedemptionStatus.Rejected, false) => "Rejected",
            (RewardRedemptionStatus.Cancelled, true) => "ملغى",
            (RewardRedemptionStatus.Cancelled, false) => "Cancelled",
            _ => status.ToString(),
        };

    public static string RedemptionStatusBadgeClass(RewardRedemptionStatus status) =>
        status switch
        {
            RewardRedemptionStatus.Pending => "pts-badge--warning",
            RewardRedemptionStatus.Approved => "pts-badge--info",
            RewardRedemptionStatus.Redeemed => "pts-badge--success",
            RewardRedemptionStatus.Rejected => "pts-badge--danger",
            RewardRedemptionStatus.Cancelled => "pts-badge--muted",
            _ => "pts-badge--muted",
        };

    public static string SeasonStatusLabel(PointsSeasonStatus status, bool isArabic = true) =>
        (status, isArabic) switch
        {
            (PointsSeasonStatus.Active, true) => "نشط حالياً",
            (PointsSeasonStatus.Active, false) => "Active",
            (PointsSeasonStatus.Upcoming, true) => "قادم",
            (PointsSeasonStatus.Upcoming, false) => "Upcoming",
            (PointsSeasonStatus.Closed, true) => "مغلق",
            (PointsSeasonStatus.Closed, false) => "Closed",
            _ => status.ToString(),
        };
}
