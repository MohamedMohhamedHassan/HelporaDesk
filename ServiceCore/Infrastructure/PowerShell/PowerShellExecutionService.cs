using System;
using System.Collections.Generic;
using System.Management.Automation;
using System.Threading;
using System.Threading.Tasks;

namespace ServiceCore.Infrastructure.PowerShell
{
    public class PowerShellExecutionService : IPowerShellExecutionService
    {
        public async Task<IEnumerable<dynamic>> ExecuteScriptAsync(string script, CancellationToken cancellationToken = default)
        {
            return await Task.Run(() =>
            {
                using var ps = System.Management.Automation.PowerShell.Create();
                ps.AddScript(script);
                var results = ps.Invoke();

                if (ps.HadErrors)
                {
                    var errors = ps.Streams.Error.ReadAll();
                    throw new Exception($"PowerShell execution failed: {errors[0].Exception.Message}");
                }

                var output = new List<dynamic>();
                foreach (var result in results)
                {
                    output.Add(result.BaseObject);
                }

                return output;
            }, cancellationToken);
        }

        public async Task<IEnumerable<dynamic>> ExecuteCommandAsync(string command, IDictionary<string, object> parameters, CancellationToken cancellationToken = default)
        {
            return await Task.Run(() =>
            {
                using var ps = System.Management.Automation.PowerShell.Create();
                ps.AddCommand(command);

                if (parameters != null)
                {
                    foreach (var param in parameters)
                    {
                        ps.AddParameter(param.Key, param.Value);
                    }
                }

                var results = ps.Invoke();

                if (ps.HadErrors)
                {
                    var errors = ps.Streams.Error.ReadAll();
                    throw new Exception($"PowerShell command failed: {errors[0].Exception.Message}");
                }

                var output = new List<dynamic>();
                foreach (var result in results)
                {
                    output.Add(result.BaseObject);
                }

                return output;
            }, cancellationToken);
        }
    }
}
