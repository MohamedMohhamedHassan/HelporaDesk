using Microsoft.EntityFrameworkCore;

namespace ServiceCore.Data
{
    public static class EnterpriseSchemaInitializer
    {
        public static void EnsureEnterpriseSchema(ServiceCoreDbContext db)
        {
            db.Database.ExecuteSqlRaw(@"
IF OBJECT_ID('[Permissions]', 'U') IS NULL
BEGIN
    CREATE TABLE [Permissions] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Permissions] PRIMARY KEY,
        [Module] NVARCHAR(100) NOT NULL,
        [Action] NVARCHAR(50) NOT NULL,
        [Key] NVARCHAR(200) NOT NULL,
        [Description] NVARCHAR(500) NULL,
        [IsActive] BIT NOT NULL DEFAULT 1
    );
    CREATE UNIQUE INDEX [IX_Permissions_Key] ON [Permissions]([Key]);
END

IF COL_LENGTH('Roles', 'IsActiveDirectoryManaged') IS NULL ALTER TABLE [Roles] ADD [IsActiveDirectoryManaged] BIT NOT NULL DEFAULT 0;
IF COL_LENGTH('Roles', 'SourceAdGroupSid') IS NULL ALTER TABLE [Roles] ADD [SourceAdGroupSid] NVARCHAR(256) NULL;
IF COL_LENGTH('RolePermissions', 'RoleId') IS NULL ALTER TABLE [RolePermissions] ADD [RoleId] INT NULL;
IF COL_LENGTH('RolePermissions', 'PermissionId') IS NULL ALTER TABLE [RolePermissions] ADD [PermissionId] INT NULL;
IF COL_LENGTH('RolePermissions', 'IsActiveDirectoryInherited') IS NULL ALTER TABLE [RolePermissions] ADD [IsActiveDirectoryInherited] BIT NOT NULL DEFAULT 0;
IF COL_LENGTH('RolePermissions', 'Source') IS NULL ALTER TABLE [RolePermissions] ADD [Source] NVARCHAR(500) NULL;

IF OBJECT_ID('[ActiveDirectoryUsers]', 'U') IS NULL
BEGIN
    CREATE TABLE [ActiveDirectoryUsers] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_ActiveDirectoryUsers] PRIMARY KEY,
        [SamAccountName] NVARCHAR(150) NOT NULL,
        [UserPrincipalName] NVARCHAR(250) NULL,
        [DisplayName] NVARCHAR(250) NULL,
        [Email] NVARCHAR(250) NULL,
        [Department] NVARCHAR(150) NULL,
        [JobTitle] NVARCHAR(150) NULL,
        [ManagerDn] NVARCHAR(500) NULL,
        [OfficeLocation] NVARCHAR(150) NULL,
        [DistinguishedName] NVARCHAR(1000) NOT NULL,
        [ObjectGuid] NVARCHAR(64) NOT NULL,
        [ObjectSid] NVARCHAR(256) NULL,
        [IsEnabled] BIT NOT NULL,
        [LastSyncedAt] DATETIME2 NOT NULL
    );
    CREATE UNIQUE INDEX [IX_ActiveDirectoryUsers_ObjectGuid] ON [ActiveDirectoryUsers]([ObjectGuid]);
END

IF OBJECT_ID('[ActiveDirectoryGroups]', 'U') IS NULL
BEGIN
    CREATE TABLE [ActiveDirectoryGroups] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_ActiveDirectoryGroups] PRIMARY KEY,
        [Name] NVARCHAR(250) NOT NULL,
        [SamAccountName] NVARCHAR(150) NOT NULL,
        [DistinguishedName] NVARCHAR(1000) NOT NULL,
        [ObjectGuid] NVARCHAR(64) NOT NULL,
        [ObjectSid] NVARCHAR(256) NULL,
        [GroupType] NVARCHAR(100) NULL,
        [Description] NVARCHAR(1000) NULL,
        [LastSyncedAt] DATETIME2 NOT NULL
    );
    CREATE UNIQUE INDEX [IX_ActiveDirectoryGroups_ObjectGuid] ON [ActiveDirectoryGroups]([ObjectGuid]);
END

IF OBJECT_ID('[ActiveDirectoryOrganizationalUnits]', 'U') IS NULL
BEGIN
    CREATE TABLE [ActiveDirectoryOrganizationalUnits] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_ActiveDirectoryOrganizationalUnits] PRIMARY KEY,
        [Name] NVARCHAR(250) NOT NULL,
        [DistinguishedName] NVARCHAR(1000) NOT NULL,
        [ParentDistinguishedName] NVARCHAR(1000) NULL,
        [ObjectGuid] NVARCHAR(64) NOT NULL,
        [LinkedGroupPolicyIds] NVARCHAR(MAX) NULL,
        [LastSyncedAt] DATETIME2 NOT NULL
    );
    CREATE UNIQUE INDEX [IX_ActiveDirectoryOrganizationalUnits_ObjectGuid] ON [ActiveDirectoryOrganizationalUnits]([ObjectGuid]);
END

IF OBJECT_ID('[ActiveDirectoryUserGroups]', 'U') IS NULL
BEGIN
    CREATE TABLE [ActiveDirectoryUserGroups] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_ActiveDirectoryUserGroups] PRIMARY KEY,
        [ActiveDirectoryUserId] INT NOT NULL,
        [ActiveDirectoryGroupId] INT NOT NULL,
        [IsDirect] BIT NOT NULL,
        [SourceDn] NVARCHAR(1000) NULL,
        [LastSyncedAt] DATETIME2 NOT NULL,
        CONSTRAINT [FK_ActiveDirectoryUserGroups_Users] FOREIGN KEY ([ActiveDirectoryUserId]) REFERENCES [ActiveDirectoryUsers]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ActiveDirectoryUserGroups_Groups] FOREIGN KEY ([ActiveDirectoryGroupId]) REFERENCES [ActiveDirectoryGroups]([Id]) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX [IX_ActiveDirectoryUserGroups_User_Group] ON [ActiveDirectoryUserGroups]([ActiveDirectoryUserId], [ActiveDirectoryGroupId]);
END

IF OBJECT_ID('[GroupPolicies]', 'U') IS NULL
BEGIN
    CREATE TABLE [GroupPolicies] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_GroupPolicies] PRIMARY KEY,
        [Name] NVARCHAR(250) NOT NULL,
        [Guid] NVARCHAR(64) NOT NULL,
        [DistinguishedName] NVARCHAR(1000) NULL,
        [Status] NVARCHAR(50) NOT NULL,
        [LinkedOuDn] NVARCHAR(1000) NULL,
        [SecurityFiltering] NVARCHAR(MAX) NULL,
        [WmiFilter] NVARCHAR(MAX) NULL,
        [LastModifiedAt] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(250) NULL,
        [IsEnabled] BIT NOT NULL,
        [LastSyncedAt] DATETIME2 NOT NULL
    );
    CREATE UNIQUE INDEX [IX_GroupPolicies_Guid] ON [GroupPolicies]([Guid]);
END

IF OBJECT_ID('[PolicyMappings]', 'U') IS NULL
BEGIN
    CREATE TABLE [PolicyMappings] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_PolicyMappings] PRIMARY KEY,
        [GroupPolicyId] INT NULL,
        [ActiveDirectoryGroupId] INT NULL,
        [ApplicationModule] NVARCHAR(100) NOT NULL,
        [PermissionAction] NVARCHAR(50) NOT NULL,
        [IsEnabled] BIT NOT NULL,
        [CreatedAt] DATETIME2 NOT NULL,
        [UpdatedAt] DATETIME2 NOT NULL,
        CONSTRAINT [FK_PolicyMappings_GroupPolicies] FOREIGN KEY ([GroupPolicyId]) REFERENCES [GroupPolicies]([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_PolicyMappings_ActiveDirectoryGroups] FOREIGN KEY ([ActiveDirectoryGroupId]) REFERENCES [ActiveDirectoryGroups]([Id]) ON DELETE SET NULL
    );
END

IF OBJECT_ID('[UserRoles]', 'U') IS NULL
BEGIN
    CREATE TABLE [UserRoles] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_UserRoles] PRIMARY KEY,
        [UserId] INT NOT NULL,
        [RoleId] INT NOT NULL,
        [IsActiveDirectoryInherited] BIT NOT NULL,
        [SourceAdGroupSid] NVARCHAR(256) NULL,
        [CreatedAt] DATETIME2 NOT NULL,
        CONSTRAINT [FK_UserRoles_Users] FOREIGN KEY ([UserId]) REFERENCES [Users]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_UserRoles_Roles] FOREIGN KEY ([RoleId]) REFERENCES [Roles]([Id]) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX [IX_UserRoles_User_Role] ON [UserRoles]([UserId], [RoleId]);
END

IF OBJECT_ID('[EffectivePermissionSnapshots]', 'U') IS NULL
BEGIN
    CREATE TABLE [EffectivePermissionSnapshots] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_EffectivePermissionSnapshots] PRIMARY KEY,
        [UserId] INT NULL,
        [UserKey] NVARCHAR(150) NOT NULL,
        [Module] NVARCHAR(100) NOT NULL,
        [Action] NVARCHAR(50) NOT NULL,
        [IsAllowed] BIT NOT NULL,
        [Source] NVARCHAR(50) NOT NULL,
        [SourceName] NVARCHAR(500) NULL,
        [CalculatedAt] DATETIME2 NOT NULL
    );
END

IF OBJECT_ID('[SyncJobs]', 'U') IS NULL
BEGIN
    CREATE TABLE [SyncJobs] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_SyncJobs] PRIMARY KEY,
        [Type] NVARCHAR(100) NOT NULL,
        [Status] NVARCHAR(50) NOT NULL,
        [StartedAt] DATETIME2 NOT NULL,
        [FinishedAt] DATETIME2 NULL,
        [UsersSynced] INT NOT NULL DEFAULT 0,
        [GroupsSynced] INT NOT NULL DEFAULT 0,
        [OusSynced] INT NOT NULL DEFAULT 0,
        [GposSynced] INT NOT NULL DEFAULT 0,
        [MembershipsSynced] INT NOT NULL DEFAULT 0,
        [MappingsGenerated] INT NOT NULL DEFAULT 0,
        [ErrorMessage] NVARCHAR(MAX) NULL
    );
END

IF OBJECT_ID('[AuditLogs]', 'U') IS NULL
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_AuditLogs] PRIMARY KEY,
        [Actor] NVARCHAR(250) NULL,
        [Action] NVARCHAR(100) NOT NULL,
        [EntityType] NVARCHAR(100) NULL,
        [EntityId] NVARCHAR(100) NULL,
        [OldValue] NVARCHAR(MAX) NULL,
        [NewValue] NVARCHAR(MAX) NULL,
        [IpAddress] NVARCHAR(100) NULL,
        [CreatedAt] DATETIME2 NOT NULL
    );
END

IF OBJECT_ID('[ActiveDirectoryAuditEvents]', 'U') IS NULL
BEGIN
    CREATE TABLE [ActiveDirectoryAuditEvents] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_ActiveDirectoryAuditEvents] PRIMARY KEY,
        [EventRecordId] BIGINT NOT NULL,
        [EventId] INT NOT NULL,
        [DomainController] NVARCHAR(100) NOT NULL,
        [Category] NVARCHAR(80) NOT NULL,
        [Severity] NVARCHAR(30) NOT NULL,
        [Actor] NVARCHAR(250) NULL,
        [TargetAccount] NVARCHAR(250) NULL,
        [SourceIpAddress] NVARCHAR(100) NULL,
        [WorkstationName] NVARCHAR(100) NULL,
        [LogonType] NVARCHAR(100) NULL,
        [ObjectName] NVARCHAR(250) NULL,
        [Message] NVARCHAR(MAX) NULL,
        [RawPropertiesJson] NVARCHAR(MAX) NULL,
        [EventTimeUtc] DATETIME2 NOT NULL,
        [CollectedAt] DATETIME2 NOT NULL
    );
    CREATE UNIQUE INDEX [IX_ActiveDirectoryAuditEvents_SourceRecord] ON [ActiveDirectoryAuditEvents]([DomainController], [EventRecordId]);
    CREATE INDEX [IX_ActiveDirectoryAuditEvents_TimeCategory] ON [ActiveDirectoryAuditEvents]([EventTimeUtc], [EventId], [Category]);
END

IF OBJECT_ID('[MonitoringAgents]', 'U') IS NULL
BEGIN
    CREATE TABLE [MonitoringAgents] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_MonitoringAgents] PRIMARY KEY,
        [DeviceName] NVARCHAR(100) NOT NULL,
        [SystemUser] NVARCHAR(100) NOT NULL,
        [HelporaUserId] INT NULL,
        [IpAddress] NVARCHAR(100) NULL,
        [OsPlatform] NVARCHAR(50) NOT NULL DEFAULT N'Windows',
        [LastPing] DATETIME2 NOT NULL,
        [IsActive] BIT NOT NULL DEFAULT 1,
        [AuthKey] NVARCHAR(100) NOT NULL,
        [Version] NVARCHAR(100) NULL,
        [LatestStateJson] NVARCHAR(MAX) NULL
    );
END

IF OBJECT_ID('[MonitoringAgents]', 'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_MonitoringAgents_DeviceName_SystemUser' AND object_id = OBJECT_ID('[MonitoringAgents]'))
    BEGIN
        CREATE INDEX [IX_MonitoringAgents_DeviceName_SystemUser] ON [MonitoringAgents] ([DeviceName], [SystemUser]);
    END
    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_MonitoringAgents_AuthKey' AND object_id = OBJECT_ID('[MonitoringAgents]'))
    BEGIN
        CREATE UNIQUE INDEX [IX_MonitoringAgents_AuthKey] ON [MonitoringAgents] ([AuthKey]);
    END
END

IF OBJECT_ID('[MonitoringLogs]', 'U') IS NULL
BEGIN
    CREATE TABLE [MonitoringLogs] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_MonitoringLogs] PRIMARY KEY,
        [AgentId] INT NOT NULL,
        [Timestamp] DATETIME2 NOT NULL,
        [LogType] NVARCHAR(50) NOT NULL,
        [Content] NVARCHAR(MAX) NOT NULL,
        [Severity] NVARCHAR(20) NOT NULL DEFAULT N'Info',
        [Metadata] NVARCHAR(MAX) NULL
    );
    CREATE INDEX [IX_MonitoringLogs_AgentId] ON [MonitoringLogs]([AgentId]);
END

IF OBJECT_ID('[AiStudioSessions]', 'U') IS NULL
BEGIN
    CREATE TABLE [AiStudioSessions] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_AiStudioSessions] PRIMARY KEY,
        [UserId] NVARCHAR(150) NOT NULL,
        [Title] NVARCHAR(250) NOT NULL,
        [Mode] NVARCHAR(50) NOT NULL,
        [CreatedAt] DATETIME2 NOT NULL,
        [UpdatedAt] DATETIME2 NOT NULL
    );
END

IF OBJECT_ID('[AiStudioMessages]', 'U') IS NULL
BEGIN
    CREATE TABLE [AiStudioMessages] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_AiStudioMessages] PRIMARY KEY,
        [SessionId] INT NOT NULL,
        [Role] NVARCHAR(50) NOT NULL,
        [Prompt] NVARCHAR(MAX) NOT NULL,
        [ImageDataUrl] NVARCHAR(MAX) NULL,
        [InputImageUrl] NVARCHAR(MAX) NULL,
        [Mode] NVARCHAR(50) NOT NULL,
        [CreatedAt] DATETIME2 NOT NULL,
        CONSTRAINT [FK_AiStudioMessages_AiStudioSessions] FOREIGN KEY ([SessionId]) REFERENCES [AiStudioSessions]([Id]) ON DELETE CASCADE
    );
END
");
        }
    }
}
