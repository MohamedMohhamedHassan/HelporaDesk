using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models
{
    public class Project
    {
        public int Id { get; set; }
        
        [Required]
        [StringLength(150)]
        public string? Name { get; set; }

        public string? Description { get; set; }

        [StringLength(50)]
        public string? Status { get; set; } // Planning, Active, On Hold, Completed

        [StringLength(50)]
        public string? Priority { get; set; } // Low, Medium, High, Critical

        [DataType(DataType.DateTime)]
        public DateTime StartDate { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime EndDate { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = ServiceCore.Helpers.CairoTime.Now;

        [DataType(DataType.DateTime)]
        public DateTime? UpdatedAt { get; set; }

        // This replaces the simple "Lead" string with a relationship if desired, 
        // but keeping the string as a fallback or display name is fine too. 
        // We will add an OwnerId for the relationship.
        public string? Lead { get; set; }

        public int? OwnerId { get; set; }
        public User? Owner { get; set; }

        public int? TeamLeadId { get; set; }
        public User? TeamLead { get; set; }

        // Creator — the user who originally created the project
        public int? CreatorId { get; set; }
        public User? Creator { get; set; }

        public int? ContractId { get; set; }
        public Contract? Contract { get; set; }

        public ICollection<User> TeamMembers { get; set; } = new List<User>();

        // Follow-Up and Executive teams
        public ICollection<User> FollowUpMembers { get; set; } = new List<User>();
        public ICollection<User> ExecutiveMembers { get; set; } = new List<User>();

        public ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();
        public ICollection<Milestone> Milestones { get; set; } = new List<Milestone>();

        public int? LocationId { get; set; }
        public Location? Location { get; set; }

        // Nullable during the approved mapping phase; enforcement is disabled until mappings are approved.
        public int? CompanyId { get; set; }
        public Company? Company { get; set; }
    }
}
