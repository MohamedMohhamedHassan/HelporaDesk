using System;
using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models
{
    public class UserLoginAttempt
    {
        public int Id { get; set; }
        
        [Required]
        public int UserId { get; set; }
        public User? User { get; set; }

        public DateTime AttemptedAt { get; set; } = DateTime.UtcNow;

        public bool IsSuccessful { get; set; }

        [MaxLength(64)]
        public string? IpAddress { get; set; }

        [MaxLength(256)]
        public string? UserAgent { get; set; }
    }

    public class UserMfaOtp
    {
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }
        public User? User { get; set; }

        [Required]
        [MaxLength(128)]
        public string CodeHash { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime ExpiresAt { get; set; }

        public DateTime? UsedAt { get; set; }

        public int AttemptCount { get; set; }
    }
}
