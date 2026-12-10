using System.Security.Claims;
using ServiceCore.Models;

namespace ServiceCore.Services
{
    public interface IUserSelectionService
    {
        /// <summary>
        /// Active users for Team Member / Assignee dropdowns.
        /// Super Admin (Admin role) sees all active users; Department Admin (Team Leader) sees only their department.
        /// </summary>
        Task<List<User>> GetTeamMemberCandidatesAsync(ClaimsPrincipal principal);

        /// <summary>
        /// Active users for general selection dropdowns (Owner, Approver, Assignee, etc.).
        /// </summary>
        Task<List<User>> GetSelectableUsersAsync(ClaimsPrincipal principal);

        /// <summary>
        /// Filters a collection to active users only, ordered by name.
        /// </summary>
        List<User> FilterActiveUsers(IEnumerable<User> users);

        /// <summary>
        /// Returns true when every id is an allowed team-member candidate for the principal.
        /// </summary>
        Task<bool> AreValidTeamMemberIdsAsync(ClaimsPrincipal principal, IEnumerable<int> userIds);
    }
}
