using System;
using System.Collections.Generic;

namespace ServiceCore.Models
{
    public class HelpChatMessage
    {
        public int Id { get; set; }
        public int ConversationId { get; set; }
        public HelpChatConversation? Conversation { get; set; }
        public string Role { get; set; } = "user";
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = ServiceCore.Helpers.CairoTime.Now;
        public ICollection<HelpChatAttachment> Attachments { get; set; } = new List<HelpChatAttachment>();
    }
}
