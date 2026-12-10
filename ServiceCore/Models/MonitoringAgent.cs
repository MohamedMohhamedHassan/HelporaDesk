using System;
using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models
{
    public class MonitoringAgent
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string DeviceName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string SystemUser { get; set; } = string.Empty;

        public int? HelporaUserId { get; set; }
        public User? HelporaUser { get; set; }

        public string? IpAddress { get; set; }
        
        [StringLength(50)]
        public string OsPlatform { get; set; } = "Windows";

        public DateTime LastPing { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        [Required]
        [StringLength(100)]
        public string AuthKey { get; set; } = Guid.NewGuid().ToString("N");

        public string? Version { get; set; }

        public string? LatestStateJson { get; set; } // Stores hardware/process JSON

        public ICollection<Asset> Assets { get; set; } = new List<Asset>();

    }
}
