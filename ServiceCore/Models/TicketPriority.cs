using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models
{
    public class TicketPriority
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Name { get; set; } = string.Empty;

        public int SlaHours { get; set; } = 24;
    }
}
