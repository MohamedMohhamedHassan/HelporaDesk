namespace ServiceCore.Application.AdSync
{
    public class ActiveDirectorySettings
    {
        public bool Enabled { get; set; }
        public string? Domain { get; set; }
        public string? LdapServer { get; set; }
        public string? Server { get; set; }
        public string? BaseDn { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; }
        public bool UseSsl { get; set; }
        public int SyncIntervalMinutes { get; set; } = 30;
        public bool AuditEnabled { get; set; } = true;
        public int AuditPollIntervalMinutes { get; set; } = 5;
        public int AuditLookbackMinutes { get; set; } = 30;
        public int AuditMaxEventsPerPoll { get; set; } = 500;
        public string[]? AuditDomainControllers { get; set; }

        public string EffectiveServer => !string.IsNullOrWhiteSpace(LdapServer) ? LdapServer! : (Server ?? string.Empty);
        public IReadOnlyCollection<string> EffectiveAuditDomainControllers =>
            AuditDomainControllers != null && AuditDomainControllers.Length > 0
                ? AuditDomainControllers.Where(dc => !string.IsNullOrWhiteSpace(dc)).Select(dc => dc.Trim()).ToArray()
                : string.IsNullOrWhiteSpace(EffectiveServer) ? Array.Empty<string>() : new[] { EffectiveServer };
    }
}
