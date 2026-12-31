namespace Hafiz.Application.DTO.SuperAdmin
{
    public class PlatformStatsDto
    {
        public int InstitutesCount { get; set; }
        public int ActiveInstitutesCount { get; set; }
        public int StudentsCount { get; set; }
        public int TeachersCount { get; set; }
        public int ParentsCount { get; set; }
        public int ClassesCount { get; set; }

        public int TotalWirdsCount { get; set; }
        public int CompletedWirdsCount { get; set; }
        public decimal TotalPagesAssigned { get; set; }
        public decimal TotalJuzAssigned { get; set; }
        public decimal CompletedPages { get; set; }
        public decimal CompletedJuz { get; set; }

        public int MatnAssignmentsCount { get; set; }
        public int SanadSessionsCount { get; set; }
        public int CertificatesIssuedCount { get; set; }
    }
}
