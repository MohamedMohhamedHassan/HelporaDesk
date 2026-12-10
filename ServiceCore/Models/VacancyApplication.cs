using System;
using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models
{
    public class VacancyApplication
    {
        public int Id { get; set; }

        public int OpenVacancyId { get; set; }
        public OpenVacancy? OpenVacancy { get; set; }

        [Required]
        [StringLength(150)]
        public string ApplicantName { get; set; } = string.Empty;

        public int? Age { get; set; }

        [Required]
        [StringLength(50)]
        public string PhoneNumber { get; set; } = string.Empty;

        [StringLength(150)]
        public string? Email { get; set; }

        [StringLength(255)]
        public string? CvFileName { get; set; }

        [StringLength(500)]
        public string? CvFilePath { get; set; }

        public long? CvFileSize { get; set; }

        public byte[]? CvData { get; set; }

        public string? Notes { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "New"; // New, Reviewed, Shortlisted, Interview, Hired, Rejected

        public DateTime SubmittedAt { get; set; } = ServiceCore.Helpers.CairoTime.Now;
    }
}
