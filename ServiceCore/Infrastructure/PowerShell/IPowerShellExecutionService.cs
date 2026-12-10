using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ServiceCore.Infrastructure.PowerShell
{
    public interface IPowerShellExecutionService
    {
        Task<IEnumerable<dynamic>> ExecuteScriptAsync(string script, CancellationToken cancellationToken = default);
        Task<IEnumerable<dynamic>> ExecuteCommandAsync(string command, IDictionary<string, object> parameters, CancellationToken cancellationToken = default);
    }
}
