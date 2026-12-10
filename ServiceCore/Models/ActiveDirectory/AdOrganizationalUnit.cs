using System;
using System.Collections.Generic;

namespace ServiceCore.Models
{
    public class AdOrganizationalUnit
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string DistinguishedName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public Guid? ParentId { get; set; }

        public AdOrganizationalUnit? Parent { get; set; }
        public ICollection<AdOrganizationalUnit> Children { get; set; } = new List<AdOrganizationalUnit>();
        public ICollection<AdGpoLink> LinkedPolicies { get; set; } = new List<AdGpoLink>();

        public DateTime LastSyncedAt { get; set; }
    }
}
