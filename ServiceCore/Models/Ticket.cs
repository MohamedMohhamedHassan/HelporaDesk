using System;
using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models
{
    public class Ticket
    {
        public int Id { get; set; }
        
        [Required]
        [StringLength(200)]
        public string? Subject { get; set; }

        [StringLength(2000)]
        public string? Description { get; set; }

        // Foreign Keys & Navigation
        public int StatusId { get; set; }
        public TicketStatus? Status { get; set; }

        public int PriorityId { get; set; }
        public TicketPriority? Priority { get; set; }

        public int CategoryId { get; set; }
        public TicketCategory? Category { get; set; }

        public int? AssetId { get; set; }
        public Asset? Asset { get; set; }

        public int? RequesterId { get; set; }
        public User? Requester { get; set; }

        public int? AssignedId { get; set; }
        public User? Assigned { get; set; }

        [DataType(DataType.DateTime)]
        public int? ContractId { get; set; }
        public Contract? Contract { get; set; }

        public int? LocationId { get; set; }
        public Location? Location { get; set; }


        public DateTime CreatedAt { get; set; } = ServiceCore.Helpers.CairoTime.Now;

        [DataType(DataType.DateTime)]
        public DateTime? UpdatedAt { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? DueDate { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? ResolutionDate { get; set; }

        public ICollection<TicketComment> Comments { get; set; } = new List<TicketComment>();
        public ICollection<TicketAttachment> Attachments { get; set; } = new List<TicketAttachment>();

        public ICollection<TicketLink> LinkedFrom { get; set; } = new List<TicketLink>();
        public ICollection<TicketLink> LinkedTo { get; set; } = new List<TicketLink>();

        public void CalculateDueDate(TicketPriority priority)
        {
            DueDate = CreatedAt.AddHours(priority.SlaHours);
        }
    }
}

