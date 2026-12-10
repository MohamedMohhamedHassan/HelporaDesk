using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;

namespace ServiceCore.Services;

public sealed class AccessScopeService : IAccessScopeService
{
    private readonly ServiceCoreDbContext _db;

    public AccessScopeService(ServiceCoreDbContext db) => _db = db;

    public async Task<bool> HasAccessAsync(ClaimsPrincipal principal, string module, int? locationId, string? department, CancellationToken cancellationToken = default)
    {
        return principal?.Identity?.IsAuthenticated == true;
    }

    public async Task<IReadOnlyList<int>> GetAllowedLocationIdsAsync(ClaimsPrincipal principal, string module, CancellationToken cancellationToken = default)
    {
        if (principal?.Identity?.IsAuthenticated != true) return Array.Empty<int>();
        return await _db.Locations.AsNoTracking().Select(l => l.Id).ToListAsync(cancellationToken);
    }

    public Task<IReadOnlyList<UserAccessScope>> GetScopesAsync(int userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<UserAccessScope>>(Array.Empty<UserAccessScope>());

    public async Task ReplaceScopesAsync(int userId, IEnumerable<UserAccessScope> scopes, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
    }

}
