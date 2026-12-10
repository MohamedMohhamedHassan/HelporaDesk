using System;

namespace ServiceCore.Models
{
    public class AdComputer
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string DistinguishedName { get; set; } = string.Empty;
        public string OperatingSystem { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public DateTime? LastLogon { get; set; }
        public bool IsEnabled { get; set; }

        public Guid? OrganizationalUnitId { get; set; }
        public AdOrganizationalUnit? OrganizationalUnit { get; set; }

        public DateTime LastSyncedAt { get; set; }
    }
}
