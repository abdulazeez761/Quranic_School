using System;
using System.Collections.Generic;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Application.Services.Points;

/// <summary>
/// Produces sensible, fully editable initial default rules for a newly configured institute.
/// Administrators can customize, deactivate, or delete any of these rules from the dashboard.
/// </summary>
public static class DefaultPointsRulesFactory
{
    public static List<PointsRule> CreateDefaults(Guid instituteId, Guid? createdByUserId = null)
    {
        var now = DateTime.UtcNow;

        PointsRule Make(
            string name,
            string description,
            PointsActivityCategory category,
            PointsActivityType type,
            PointsCalculationUnit unit,
            decimal pointsValue,
            decimal? minQty = null,
            int? periodDays = null,
            AssignmentStatus? quality = null,
            decimal? minScore = null,
            decimal? maxPerSession = null,
            decimal? maxPerDay = null,
            PointsAwardTrigger trigger = PointsAwardTrigger.OnActivityCompleted,
            bool isActive = true,
            int priority = 10
        ) =>
            new()
            {
                Id = Guid.NewGuid(),
                InstituteId = instituteId,
                Name = name,
                Description = description,
                Category = category,
                ActivityType = type,
                CalculationUnit = unit,
                PointsValue = pointsValue,
                MinimumQuantity = minQty,
                ThresholdPeriodDays = periodDays,
                RequiredQuality = quality,
                MinimumScore = minScore,
                MaxPointsPerSession = maxPerSession,
                MaxPointsPerDay = maxPerDay,
                TriggerTiming = trigger,
                IsActive = isActive,
                Priority = priority,
                CreatedAtUtc = now,
                CreatedByUserId = createdByUserId,
            };

        return new List<PointsRule>
        {
            // ================= Attendance =================
            Make(
                "حضور الحلقة",
                "النقاط الأساسية عند تسجيل حضور الطالب في الجلسة.",
                PointsActivityCategory.Attendance,
                PointsActivityType.AttendancePresent,
                PointsCalculationUnit.Fixed,
                10m,
                trigger: PointsAwardTrigger.OnActivityRecorded,
                priority: 100
            ),
            Make(
                "مكافأة الالتزام بالوقت",
                "مكافأة إضافية عند الحضور في الوقت المحدد دون تأخير.",
                PointsActivityCategory.Attendance,
                PointsActivityType.AttendanceOnTimeBonus,
                PointsCalculationUnit.Fixed,
                2m,
                trigger: PointsAwardTrigger.OnActivityRecorded,
                priority: 90
            ),
            Make(
                "خصم التأخير",
                "النقاط المطبّقة عند حضور الطالب متأخراً (تُضاف كقيمة سالبة للخصم أو موجبة مخفضة).",
                PointsActivityCategory.Attendance,
                PointsActivityType.AttendanceLate,
                PointsCalculationUnit.Fixed,
                -3m,
                trigger: PointsAwardTrigger.OnActivityRecorded,
                priority: 80
            ),
            Make(
                "خصم الغياب بدون عذر",
                "خصم نقاط عند غياب الطالب بدون عذر مقبول.",
                PointsActivityCategory.Attendance,
                PointsActivityType.AttendanceUnexcusedAbsence,
                PointsCalculationUnit.Fixed,
                -10m,
                trigger: PointsAwardTrigger.OnActivityRecorded,
                priority: 70
            ),
            Make(
                "الغياب بعذر",
                "النقاط عند تسجيل غياب بعذر (افتراضياً 0 نقطة).",
                PointsActivityCategory.Attendance,
                PointsActivityType.AttendanceExcusedAbsence,
                PointsCalculationUnit.Fixed,
                0m,
                trigger: PointsAwardTrigger.OnActivityRecorded,
                priority: 60
            ),
            Make(
                "مكافأة أسبوع حضور كامل",
                "مكافأة عند إتمام 5 جلسات حضور متتالية خلال 7 أيام دون غياب.",
                PointsActivityCategory.Attendance,
                PointsActivityType.AttendanceFullWeekBonus,
                PointsCalculationUnit.Session,
                15m,
                minQty: 5m,
                periodDays: 7,
                trigger: PointsAwardTrigger.OnActivityRecorded,
                priority: 50
            ),

            // ================= Quran Memorization =================
            Make(
                "حفظ جديد (لكل صفحة)",
                "نقاط الحفظ الجديد المحسوبة على عدد الصفحات المحفوظة (أو ما يعادلها).",
                PointsActivityCategory.Memorization,
                PointsActivityType.QuranMemorization,
                PointsCalculationUnit.Page,
                10m,
                minQty: 0.25m,
                maxPerSession: 100m,
                maxPerDay: 150m,
                priority: 100
            ),
            Make(
                "حفظ جديد (لكل جزء)",
                "نقاط الحفظ عند إدخال الورد بوحدة الجزء (معطلة افتراضياً لأن وحدة الصفحة تحول الأجزاء تلقائياً؛ فعّلها إذا أردت احتساباً مستقلاً للجزء).",
                PointsActivityCategory.Memorization,
                PointsActivityType.QuranMemorization,
                PointsCalculationUnit.Juz,
                200m,
                minQty: 0.5m,
                isActive: false,
                priority: 95
            ),
            Make(
                "حفظ جديد (لكل آية)",
                "نقاط الحفظ المباشرة لكل آية عند تفعيل الاحتساب بالآيات.",
                PointsActivityCategory.Memorization,
                PointsActivityType.QuranMemorization,
                PointsCalculationUnit.Ayah,
                1m,
                minQty: 3m,
                isActive: false,
                priority: 90
            ),
            Make(
                "مكافأة إتقان الحفظ — ممتاز",
                "مكافأة إضافية عند الحصول على تقييم (ممتاز) في ورد الحفظ.",
                PointsActivityCategory.Memorization,
                PointsActivityType.QuranMemorizationQualityBonus,
                PointsCalculationUnit.Fixed,
                5m,
                quality: AssignmentStatus.excellent,
                priority: 80
            ),
            Make(
                "مكافأة إتقان الحفظ — جيد جداً",
                "مكافأة إضافية عند الحصول على تقييم (جيد جداً) في ورد الحفظ.",
                PointsActivityCategory.Memorization,
                PointsActivityType.QuranMemorizationQualityBonus,
                PointsCalculationUnit.Fixed,
                3m,
                quality: AssignmentStatus.veryGood,
                priority: 75
            ),
            Make(
                "مكافأة إنجاز حفظ مكثف (صفحتان فأكثر)",
                "مكافأة تحفيزية إضافية عند حفظ صفحتين أو أكثر في جلسة واحدة.",
                PointsActivityCategory.Memorization,
                PointsActivityType.QuranMemorizationMilestoneBonus,
                PointsCalculationUnit.Page,
                10m,
                minQty: 2m,
                priority: 70
            ),

            // ================= Quran Revision =================
            Make(
                "مراجعة القرآن (لكل صفحة)",
                "نقاط المراجعة المحسوبة على عدد الصفحات المراجعة.",
                PointsActivityCategory.Revision,
                PointsActivityType.QuranRevision,
                PointsCalculationUnit.Page,
                5m,
                minQty: 0.5m,
                maxPerSession: 100m,
                maxPerDay: 150m,
                priority: 100
            ),
            Make(
                "مراجعة القرآن (لكل جزء)",
                "نقاط مراجعة الجزء الكامل عندما يكون الورد مسجلاً بوحدة الجزء.",
                PointsActivityCategory.Revision,
                PointsActivityType.QuranRevision,
                PointsCalculationUnit.Juz,
                50m,
                minQty: 0.5m,
                maxPerSession: 200m,
                maxPerDay: 300m,
                priority: 95
            ),
            Make(
                "مكافأة جودة المراجعة — ممتاز",
                "مكافأة إضافية عند الحصول على تقييم (ممتاز) في ورد المراجعة.",
                PointsActivityCategory.Revision,
                PointsActivityType.QuranRevisionQualityBonus,
                PointsCalculationUnit.Fixed,
                4m,
                quality: AssignmentStatus.excellent,
                priority: 80
            ),
            Make(
                "مكافأة جودة المراجعة — جيد جداً",
                "مكافأة إضافية عند الحصول على تقييم (جيد جداً) في ورد المراجعة.",
                PointsActivityCategory.Revision,
                PointsActivityType.QuranRevisionQualityBonus,
                PointsCalculationUnit.Fixed,
                2m,
                quality: AssignmentStatus.veryGood,
                priority: 75
            ),
            Make(
                "مكافأة إتمام مراجعة جزء كامل",
                "مكافأة إضافية عند مراجعة جزء كامل (20 صفحة) في جلسة واحدة.",
                PointsActivityCategory.Revision,
                PointsActivityType.QuranRevisionCompletionBonus,
                PointsCalculationUnit.Juz,
                15m,
                minQty: 1m,
                priority: 70
            ),

            // ================= Tajwid =================
            Make(
                "التلاوة والتجويد (لكل صفحة)",
                "نقاط ورد التلاوة والتجويد المحسوبة بعدد الصفحات.",
                PointsActivityCategory.Tajwid,
                PointsActivityType.QuranTajwid,
                PointsCalculationUnit.Page,
                4m,
                minQty: 0.5m,
                priority: 80
            ),

            // ================= Scientific Programs & Matun =================
            Make(
                "حضور درس علمي / مدارسة متن",
                "نقاط حضور ومدارسة درس في المتون العلمية.",
                PointsActivityCategory.ScientificProgram,
                PointsActivityType.ScientificLessonAttended,
                PointsCalculationUnit.Fixed,
                10m,
                priority: 100
            ),
            Make(
                "إتمام دراسة متن علمي",
                "نقاط عند إكمال دراسة المتن العلمي بالكامل.",
                PointsActivityCategory.ScientificProgram,
                PointsActivityType.ScientificLessonCompleted,
                PointsCalculationUnit.Fixed,
                25m,
                priority: 90
            ),
            Make(
                "حفظ المتون (لكل بيت / وحدة)",
                "نقاط حفظ المتن العلمي حسب عدد الأبيات أو الوحدات المنجزة.",
                PointsActivityCategory.ScientificProgram,
                PointsActivityType.MatnMemorized,
                PointsCalculationUnit.Verse,
                1m,
                minQty: 1m,
                maxPerSession: 50m,
                priority: 85
            ),
            Make(
                "مراجعة المتون (لكل بيت / وحدة)",
                "نقاط مراجعة المتن العلمي حسب عدد الأبيات المراجعة.",
                PointsActivityCategory.ScientificProgram,
                PointsActivityType.MatnRevised,
                PointsCalculationUnit.Verse,
                0.5m,
                minQty: 5m,
                maxPerSession: 40m,
                priority: 80
            ),
            Make(
                "إتمام حفظ متن كامل",
                "مكافأة عند إتمام حفظ المتن العلمي كاملاً.",
                PointsActivityCategory.ScientificProgram,
                PointsActivityType.MatnFullMemorizationCompleted,
                PointsCalculationUnit.Fixed,
                50m,
                priority: 75
            ),
            Make(
                "اجتياز اختبار علمي",
                "نقاط عند النجاح في اختبار المتن أو البرنامج العلمي.",
                PointsActivityCategory.ScientificProgram,
                PointsActivityType.ExamPassed,
                PointsCalculationUnit.Fixed,
                30m,
                trigger: PointsAwardTrigger.OnEvaluationPassed,
                priority: 70
            ),
            Make(
                "إتمام برنامج علمي كامل",
                "مكافأة كبرى عند إتمام جميع متون البرنامج العلمي.",
                PointsActivityCategory.ScientificProgram,
                PointsActivityType.ScientificProgramCompleted,
                PointsCalculationUnit.Fixed,
                100m,
                priority: 65
            ),

            // ================= Sanad & Ijaza =================
            Make(
                "جلسة عرض السند المقبولة (لكل صفحة)",
                "نقاط جلسة العرض المقبولة في مسار الإسناد والإجازة.",
                PointsActivityCategory.Sanad,
                PointsActivityType.SanadSessionAccepted,
                PointsCalculationUnit.Page,
                12m,
                minQty: 0.5m,
                maxPerSession: 120m,
                priority: 100
            ),
            Make(
                "اجتياز اختبار إسناد",
                "نقاط عند اجتياز اختبار مرحلي أو نهائي في مسار السند.",
                PointsActivityCategory.Sanad,
                PointsActivityType.SanadEvaluationPassed,
                PointsCalculationUnit.Fixed,
                40m,
                trigger: PointsAwardTrigger.OnEvaluationPassed,
                priority: 90
            ),
            Make(
                "نيل الإجازة أو السند",
                "مكافأة كبرى عند منح الطالب السند أو الإجازة القرآنية.",
                PointsActivityCategory.Sanad,
                PointsActivityType.SanadGranted,
                PointsCalculationUnit.Fixed,
                200m,
                priority: 80
            ),

            // ================= Competitions =================
            Make(
                "المشاركة في مسابقة قرآنية",
                "نقاط تشجيعية عند المشاركة في المسابقات القرآنية أو العلمية.",
                PointsActivityCategory.Competition,
                PointsActivityType.CompetitionParticipation,
                PointsCalculationUnit.Fixed,
                20m,
                priority: 100
            ),
            Make(
                "الفوز في مسابقة",
                "مكافأة تحقيق مركز متقدم في المسابقات.",
                PointsActivityCategory.Competition,
                PointsActivityType.CompetitionWin,
                PointsCalculationUnit.Fixed,
                100m,
                priority: 90
            ),
        };
    }
}
