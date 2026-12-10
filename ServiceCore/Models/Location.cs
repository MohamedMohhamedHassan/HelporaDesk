using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models
{
    public class Location
    {
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        // Navigation properties
        public ICollection<User> Users { get; set; } = new List<User>();
        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
        public ICollection<Asset> Assets { get; set; } = new List<Asset>();
    }
}
