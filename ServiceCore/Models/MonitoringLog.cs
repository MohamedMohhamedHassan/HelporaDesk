using System;
using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models
{
    public class MonitoringLog
    {
        public int Id { get; set; }

        public int AgentId { get; set; }
        public MonitoringAgent? Agent { get; set; }

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        [Required]
        [StringLength(50)]
        public string LogType { get; set; } = "General"; // Process, Window, System, Network, Screen

        public string Content { get; set; } = string.Empty; // Store JSON or details

        [StringLength(20)]
        public string Severity { get; set; } = "Info"; // Info, Warning, Critical

        public string? Metadata { get; set; } // Extra details like ProcessId, URL, etc.
    }
}
