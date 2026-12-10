using System;

namespace ServiceCore.Models
{
    public class HelpChatAttachment
    {
        public int Id { get; set; }
        public int MessageId { get; set; }
        public HelpChatMessage? Message { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string StoredFileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public string ContentType { get; set; } = "application/octet-stream";
        public long FileSize { get; set; }
        public DateTime UploadedAt { get; set; } = ServiceCore.Helpers.CairoTime.Now;
    }
}
