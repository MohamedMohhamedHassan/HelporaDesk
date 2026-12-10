using System.Security.Claims;
using ServiceCore.Models;

namespace ServiceCore.Services;

public interface IAccessScopeService
{
    Task<bool> HasAccessAsync(ClaimsPrincipal principal, string module, int? locationId, string? department, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<int>> GetAllowedLocationIdsAsync(ClaimsPrincipal principal, string module, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserAccessScope>> GetScopesAsync(int userId, CancellationToken cancellationToken = default);
    Task ReplaceScopesAsync(int userId, IEnumerable<UserAccessScope> scopes, CancellationToken cancellationToken = default);
}
