using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ServiceCore.Services
{
    /// <summary>
    /// Singleton background service that continuously probes three database endpoints
    /// (Local → Peer → Cloud) in priority order and exposes the currently healthy one
    /// via <see cref="ActiveConnectionString"/>.
    ///
    /// Priority order (configurable via ConnectionFailover:Order):
    ///   1. LocalConnection  – same-server SQL Server 2019
    ///   2. PeerConnection   – the other HA node
    ///   3. CloudConnection  – cloud database (final fallback)
    ///
    /// When a higher-priority endpoint recovers, the router automatically switches back.
    /// Consumers subscribe to <see cref="ConnectionChanged"/> to rebuild DbContext options.
    /// </summary>
    public sealed class DatabaseConnectionRouter : BackgroundService
    {
        public event Action<string>? ConnectionChanged;

        private volatile string _activeConnectionString = string.Empty;
        private volatile string _activeEndpointKey = string.Empty;

        public string ActiveConnectionString => _activeConnectionString;
        public string ActiveEndpointKey => _activeEndpointKey;

        private readonly IConfiguration _config;
        private readonly ILogger<DatabaseConnectionRouter> _logger;

        // Ordered list of (key, raw-connstr) resolved from appsettings.
        private List<(string Key, string ConnStr)> _endpoints = new();

        public DatabaseConnectionRouter(IConfiguration config, ILogger<DatabaseConnectionRouter> logger)
        {
            _config = config;
            _logger = logger;
            RefreshEndpoints();

            // Seed active connection synchronously so EF Core registration at startup gets a valid string.
            _activeConnectionString = ResolveStartupConnection();
        }

        /// <summary>Called once at startup by Program.cs before DI resolution completes.</summary>
        public string GetStartupConnection() => _activeConnectionString;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            int probeInterval = _config.GetValue("ConnectionFailover:ProbeIntervalSeconds", 15);
            _logger.LogInformation(
                "DatabaseConnectionRouter started. Active endpoint: [{Key}]. Probing every {Interval}s.",
                _activeEndpointKey, probeInterval);

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(probeInterval), stoppingToken).ConfigureAwait(false);
                await EvaluateBestEndpointAsync(stoppingToken).ConfigureAwait(false);
            }
        }

        private async Task EvaluateBestEndpointAsync(CancellationToken ct)
        {
            RefreshEndpoints();

            foreach (var (key, connStr) in _endpoints)
            {
                if (await CanConnectAsync(connStr, ct).ConfigureAwait(false))
                {
                    if (key != _activeEndpointKey)
                    {
                        var previous = _activeEndpointKey;
                        _activeEndpointKey = key;
                        _activeConnectionString = connStr;

                        _logger.LogWarning(
                            "DatabaseConnectionRouter: switching active endpoint [{Previous}] → [{New}].",
                            previous, key);

                        ConnectionChanged?.Invoke(connStr);
                    }
                    return;
                }

                _logger.LogDebug("DatabaseConnectionRouter: endpoint [{Key}] is unreachable.", key);
            }

            _logger.LogError("DatabaseConnectionRouter: ALL database endpoints are unreachable!");
        }

        private string ResolveStartupConnection()
        {
            int timeoutSec = _config.GetValue("ConnectionFailover:ProbeTimeoutSeconds", 3);

            foreach (var (key, connStr) in _endpoints)
            {
                try
                {
                    var builder = new SqlConnectionStringBuilder(connStr) { ConnectTimeout = timeoutSec };
                    using var conn = new SqlConnection(builder.ConnectionString);
                    conn.Open();
                    conn.Close();

                    _activeEndpointKey = key;
                    _logger.LogInformation("DatabaseConnectionRouter startup probe: [{Key}] is reachable — using as primary.", key);
                    return connStr;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("DatabaseConnectionRouter startup probe: [{Key}] unreachable — {Message}", key, ex.Message);
                }
            }

            // If nothing is reachable, fall back to the first configured endpoint so the app can still start.
            var fallback = _endpoints.FirstOrDefault();
            _activeEndpointKey = fallback.Key ?? "Unknown";
            _logger.LogError("DatabaseConnectionRouter: no endpoint reachable at startup. Using [{Key}] as best-effort.", _activeEndpointKey);
            return fallback.ConnStr ?? string.Empty;
        }

        private void RefreshEndpoints()
        {
            bool enabled = _config.GetValue("ConnectionFailover:Enabled", true);
            if (!enabled)
            {
                // Failover disabled — use only DefaultConnection.
                var single = _config.GetConnectionString("DefaultConnection") ?? string.Empty;
                _endpoints = new List<(string, string)> { ("DefaultConnection", single) };
                return;
            }

            var order = _config.GetSection("ConnectionFailover:Order").Get<string[]>()
                        ?? new[] { "LocalConnection", "PeerConnection", "CloudConnection" };

            _endpoints = order
                .Select(key => (Key: key, ConnStr: _config.GetConnectionString(key) ?? string.Empty))
                .Where(e => !string.IsNullOrWhiteSpace(e.ConnStr))
                .ToList();
        }

        private async Task<bool> CanConnectAsync(string connStr, CancellationToken ct)
        {
            int timeoutSec = _config.GetValue("ConnectionFailover:ProbeTimeoutSeconds", 3);
            try
            {
                var builder = new SqlConnectionStringBuilder(connStr) { ConnectTimeout = timeoutSec };
                using var conn = new SqlConnection(builder.ConnectionString);
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(TimeSpan.FromSeconds(timeoutSec + 1));
                await conn.OpenAsync(cts.Token).ConfigureAwait(false);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Expose all configured endpoints for use by the sync worker.</summary>
        public IReadOnlyList<(string Key, string ConnStr)> GetAllEndpoints()
        {
            var order = _config.GetSection("ConnectionFailover:Order").Get<string[]>()
                        ?? new[] { "LocalConnection", "PeerConnection", "CloudConnection" };

            var list = order
                .Select(key => (Key: key, ConnStr: _config.GetConnectionString(key) ?? string.Empty))
                .Where(e => !string.IsNullOrWhiteSpace(e.ConnStr))
                .ToList();

            if (list.Count == 0)
            {
                var def = _config.GetConnectionString("DefaultConnection") ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(def))
                    list.Add(("DefaultConnection", def));
            }

            return list.AsReadOnly();
        }
    }
}
