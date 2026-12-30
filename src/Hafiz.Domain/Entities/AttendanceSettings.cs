namespace Hafiz.Domain.Entities
{
    public class AttendanceSettings
    {
        /// <summary>
        /// عند التفعيل، يُسجَّل الطالب تلقائياً كـ "حاضر" في الحلقة بتاريخ اليوم
        /// بمجرد أن يُسند له المعلم ورداً (قرآن / متن / سند) غير مُعلَّم كـ "ورد قادم".
        /// </summary>
        public bool AutoMarkPresentOnWird { get; set; } = true;
    }
}
