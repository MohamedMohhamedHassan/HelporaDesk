using System;

namespace ServiceCore.Models
{
    public class AdGpoLink
    {
        public Guid Id { get; set; }

        public Guid GroupPolicyObjectId { get; set; }
        public AdGroupPolicyObject? GroupPolicyObject { get; set; }

        public Guid OrganizationalUnitId { get; set; }
        public AdOrganizationalUnit? OrganizationalUnit { get; set; }

        public bool IsEnabled { get; set; }
        public bool IsEnforced { get; set; }
        public int LinkOrder { get; set; }
    }
}
