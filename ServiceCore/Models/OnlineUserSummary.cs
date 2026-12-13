namespace ServiceCore.Models
{
    public sealed class OnlineUserSummary
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Role { get; set; }
        public string? Department { get; set; }
        public DateTime LastSeenAt { get; set; }
    }
}
