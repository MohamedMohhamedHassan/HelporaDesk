using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ServiceCore.Models
{
    public class OpenVacancy
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string JobTitle { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Department { get; set; }

        public int? LocationId { get; set; }
        [NotMapped]
        public Location? Location { get; set; }

        [StringLength(150)]
        public string? LocationName { get; set; }

        [Required]
        public string Responsibilities { get; set; } = string.Empty;

        [Required]
        public string Requirements { get; set; } = string.Empty;

        [StringLength(200)]
        [EmailAddress]
        public string? NotificationEmail { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Open"; // Open, On Hold, Closed

        public int? CreatedById { get; set; }
        [NotMapped]
        public User? CreatedBy { get; set; }

        public DateTime CreatedAt { get; set; } = ServiceCore.Helpers.CairoTime.Now;
        public DateTime? UpdatedAt { get; set; }

        public ICollection<VacancyApplication> Applications { get; set; } = new List<VacancyApplication>();
    }
}
