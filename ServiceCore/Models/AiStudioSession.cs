using System;
using System.Collections.Generic;

namespace ServiceCore.Models
{
    public class AiStudioSession
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string Title { get; set; } = "Untitled Session";
        public string Mode { get; set; } = "image"; // "image" or "edit"
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<AiStudioMessage> Messages { get; set; } = new List<AiStudioMessage>();
    }

    public class AiStudioMessage
    {
        public int Id { get; set; }
        public int SessionId { get; set; }
        public AiStudioSession Session { get; set; } = null!;

        public string Role { get; set; } = "user"; // "user" or "ai"
        public string Prompt { get; set; } = string.Empty;
        public string? ImageDataUrl { get; set; }   // base64 data URL for generated/uploaded image
        public string? InputImageUrl { get; set; }  // URL of the uploaded input image (edit mode)
        public string Mode { get; set; } = "image"; // "image" or "edit"
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
