namespace Hafiz.Domain.Enums;

public enum CertificateType
{
    Matn = 1,      // شهادة إتمام متن علمي
    Quran = 2,     // شهادة إتمام وحفظ القرآن الكريم أو أجزاء منه
    Sanad = 3,     // شهادة إسناد وإجازة (مستقبلي)
    General = 4,   // شهادة تقديرية عامة
    Custom = 5,    // قوالب مخصصة
    Ijaza = 6      // شهادة إجازة قرآنية بالسند المتصل
}
