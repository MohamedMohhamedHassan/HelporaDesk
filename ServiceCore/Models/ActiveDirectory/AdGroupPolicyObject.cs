using System;
using System.Collections.Generic;

namespace ServiceCore.Models
{
    public class AdGroupPolicyObject
    {
        public Guid Id { get; set; }
        public string Guid { get; set; } = string.Empty; // AD objectGuid
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public bool IsUserSettingsEnabled { get; set; }
        public bool IsComputerSettingsEnabled { get; set; }

        public string WmiFilter { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
        public DateTime ModifiedAt { get; set; }

        public ICollection<AdGpoLink> Links { get; set; } = new List<AdGpoLink>();
    }
}
