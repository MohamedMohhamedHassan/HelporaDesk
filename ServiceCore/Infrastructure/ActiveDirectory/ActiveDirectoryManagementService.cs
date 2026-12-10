using System;
using System.DirectoryServices;
using System.DirectoryServices.AccountManagement;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ServiceCore.Models;

namespace ServiceCore.Infrastructure.ActiveDirectory
{
    public interface IActiveDirectoryManagementService
    {
        Task<bool> CreateUserAsync(CreateAdUserDto dto);
        Task<bool> ToggleUserStatusAsync(string samAccountName, bool enable);
    }

    [SupportedOSPlatform("windows")]
    public class ActiveDirectoryManagementService : IActiveDirectoryManagementService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<ActiveDirectoryManagementService> _logger;

        public ActiveDirectoryManagementService(IConfiguration config, ILogger<ActiveDirectoryManagementService> logger)
        {
            _config = config;
            _logger = logger;
        }

        private PrincipalContext GetContext()
        {
            var domain = _config["ActiveDirectory:Domain"];
            var server = _config["ActiveDirectory:LdapServer"];
            var username = _config["ActiveDirectory:Username"];
            var password = _config["ActiveDirectory:Password"];
            var baseDn = _config["ActiveDirectory:BaseDn"]; // We use this as the default container

            if (!string.IsNullOrEmpty(server))
            {
                return new PrincipalContext(ContextType.Domain, server, baseDn, ContextOptions.Negotiate | ContextOptions.SecureSocketLayer, username, password);
            }
            return new PrincipalContext(ContextType.Domain, domain, baseDn, username, password);
        }

        public async Task<bool> CreateUserAsync(CreateAdUserDto dto)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using var context = GetContext();
                    
                    // Create User Principal
                    using var user = new UserPrincipal(context)
                    {
                        SamAccountName = dto.Username,
                        UserPrincipalName = $"{dto.Username}@{_config["ActiveDirectory:Domain"]}",
                        GivenName = dto.FirstName,
                        Surname = dto.LastName,
                        DisplayName = $"{dto.FirstName} {dto.LastName}",
                        EmailAddress = dto.Email,
                        Description = $"{dto.JobTitle} - {dto.Department}",
                        Enabled = true
                    };
                    
                    user.SetPassword(dto.Password);
                    user.Save();

                    // Advanced Properties using DirectoryEntry
                    if (user.GetUnderlyingObject() is DirectoryEntry de)
                    {
                        bool changed = false;

                        if (!string.IsNullOrWhiteSpace(dto.HomeDirectory))
                        {
                            de.Properties["homeDirectory"].Value = dto.HomeDirectory;
                            de.Properties["homeDrive"].Value = dto.HomeDrive ?? "Z:";
                            changed = true;
                        }

                        if (!string.IsNullOrWhiteSpace(dto.ProfilePath))
                        {
                            de.Properties["profilePath"].Value = dto.ProfilePath;
                            changed = true;
                        }

                        if (!string.IsNullOrWhiteSpace(dto.AllowedWorkstations))
                        {
                            de.Properties["userWorkstations"].Value = dto.AllowedWorkstations;
                            changed = true;
                        }
                        
                        if (!string.IsNullOrWhiteSpace(dto.Department))
                        {
                            de.Properties["department"].Value = dto.Department;
                            changed = true;
                        }

                        if (!string.IsNullOrWhiteSpace(dto.JobTitle))
                        {
                            de.Properties["title"].Value = dto.JobTitle;
                            changed = true;
                        }

                        if (changed)
                        {
                            de.CommitChanges();
                        }
                    }

                    // Add to groups
                    if (dto.GroupSamAccountNames != null && dto.GroupSamAccountNames.Count > 0)
                    {
                        foreach (var groupName in dto.GroupSamAccountNames)
                        {
                            using var group = GroupPrincipal.FindByIdentity(context, IdentityType.SamAccountName, groupName);
                            if (group != null)
                            {
                                group.Members.Add(user);
                                group.Save();
                            }
                        }
                    }

                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to create AD User {Username}", dto.Username);
                    return false;
                }
            });
        }

        public async Task<bool> ToggleUserStatusAsync(string samAccountName, bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using var context = GetContext();
                    using var user = UserPrincipal.FindByIdentity(context, IdentityType.SamAccountName, samAccountName);
                    
                    if (user == null) return false;

                    user.Enabled = enable;
                    user.Save();
                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to toggle status for AD User {Username}", samAccountName);
                    return false;
                }
            });
        }
    }
}
