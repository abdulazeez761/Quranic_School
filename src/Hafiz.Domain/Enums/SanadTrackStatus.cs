namespace Hafiz.Domain.Enums;

public enum SanadTrackStatus
{
    Active = 1,             // قيد العرض والتسميع
    Paused = 2,             // متوقف مؤقتاً
    ReadyForFinalExam = 3,  // تم إكمال المقدار ومؤهل للاختبار النهائي
    Completed = 4,          // تم الإنجاز ومنح السند/الإجازة
    Withdrawn = 5           // منسحب
}
