namespace Hafiz.Domain.Enums;

public static class ProgramTypeExtensions
{
    public static ClassWorkflow GetWorkflow(this ProgramType? programType) => programType switch
    {
        ProgramType.Matn => ClassWorkflow.Matn,
        ProgramType.Sanad or ProgramType.Ijaza => ClassWorkflow.Sanad,
        _ => ClassWorkflow.Quran
    };

    public static ClassWorkflow GetWorkflow(this ProgramType programType) =>
        ((ProgramType?)programType).GetWorkflow();
}

public static class SanadEnumExtensions
{
    public static string ToArabic(this SanadTrackType type) => type switch
    {
        SanadTrackType.Sanad => "سند غيباً",
        SanadTrackType.Ijaza => "إجازة قرآنية",
        _ => type.ToString()
    };

    public static string ToArabic(this RecitationMode mode) => mode switch
    {
        RecitationMode.FromMemory => "غيباً (عن ظهر قلب)",
        RecitationMode.FromMushaf => "نظراً (من المصحف)",
        _ => mode.ToString()
    };

    public static string ToArabic(this IjazaKind kind) => kind switch
    {
        IjazaKind.Riwaya => "إجازة بالرواية والسماع",
        IjazaKind.Iqra => "إجازة بالإقراء والتدريس",
        _ => kind.ToString()
    };

    public static string ToArabic(this SanadScope scope) => scope switch
    {
        SanadScope.FullQuran => "كامل القرآن الكريم",
        SanadScope.Partial => "أجزاء محددة",
        _ => scope.ToString()
    };

    public static string ToArabic(this SanadTrackStatus status) => status switch
    {
        SanadTrackStatus.Active => "قيد العرض",
        SanadTrackStatus.Paused => "متوقف مؤقتاً",
        SanadTrackStatus.ReadyForFinalExam => "مؤهل للاختبار النهائي",
        SanadTrackStatus.Completed => "تم الإنجاز والمنح",
        SanadTrackStatus.Withdrawn => "منسحب",
        _ => status.ToString()
    };

    public static string ToArabic(this SanadSessionResult result) => result switch
    {
        SanadSessionResult.Accepted => "مقبول ومتقن",
        SanadSessionResult.AcceptedWithNotes => "مقبول مع ملاحظات",
        SanadSessionResult.Repeat => "إعادة المقدار",
        _ => result.ToString()
    };

    public static string ToArabic(this SanadEvaluationType type) => type switch
    {
        SanadEvaluationType.Checkpoint => "اختبار مرحلي",
        SanadEvaluationType.TheoryExam => "اختبار نظري في التجويد والرواية",
        SanadEvaluationType.FinalExam => "اختبار إجازة نهائي",
        _ => type.ToString()
    };

    public static string ToArabic(this StudentSanadSource source) => source switch
    {
        StudentSanadSource.EarnedInSystem => "داخل المركز",
        StudentSanadSource.External => "سند خارجي معتمد",
        _ => source.ToString()
    };

    public static string ToArabic(this StudentSanadStatus status) => status switch
    {
        StudentSanadStatus.Active => "ساري المعتمد",
        StudentSanadStatus.Revoked => "ملغى / مسحوب",
        _ => status.ToString()
    };

    public static string ToArabic(this ClassWorkflow workflow) => workflow switch
    {
        ClassWorkflow.Quran => "حلقة قرآن كريم",
        ClassWorkflow.Matn => "حلقة متون علمية",
        ClassWorkflow.Sanad => "حلقة إسناد وإجازة",
        _ => workflow.ToString()
    };
}
