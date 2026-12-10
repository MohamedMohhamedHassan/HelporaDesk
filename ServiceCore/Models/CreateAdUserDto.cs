using System;
using System.Collections.Generic;

namespace ServiceCore.Models
{
    public class CreateAdUserDto
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string JobTitle { get; set; } = string.Empty;
        
        // Storage & Profile
        public string HomeDirectory { get; set; } = string.Empty;
        public string HomeDrive { get; set; } = string.Empty;
        public string ProfilePath { get; set; } = string.Empty;

        // Restrictions
        public string AllowedWorkstations { get; set; } = string.Empty; // Comma-separated computer names
        
        // Memberships
        public List<string> GroupSamAccountNames { get; set; } = new List<string>();
    }
}
