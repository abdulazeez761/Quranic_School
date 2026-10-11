namespace Hafiz.Domain.Enums;

public enum SanadSessionResult
{
    Accepted = 1,           // مقبول ومتقن
    AcceptedWithNotes = 2,  // مقبول مع ملاحظات
    Repeat = 3              // إعادة المقدار (لا يُحسب في التقدم)
}
