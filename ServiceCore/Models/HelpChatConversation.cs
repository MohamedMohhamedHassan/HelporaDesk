using System;
using System.Collections.Generic;

namespace ServiceCore.Models
{
    public class HelpChatConversation
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }
        public string Title { get; set; } = "New chat";
        public DateTime CreatedAt { get; set; } = ServiceCore.Helpers.CairoTime.Now;
        public DateTime UpdatedAt { get; set; } = ServiceCore.Helpers.CairoTime.Now;
        public ICollection<HelpChatMessage> Messages { get; set; } = new List<HelpChatMessage>();
    }
}
