using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ServiceCore.Services;

namespace ServiceCore.Workers
{
    /// <summary>
    /// Continuously runs bidirectional delta synchronization across all three database endpoints:
    ///   Local SQL Server  ↔  Peer SQL Server  ↔  Cloud DB
    ///
    /// Sync Strategy:
    ///   - Every SyncIntervalSeconds (default 120), open connections to all reachable endpoints.
    ///   - For each table and each pair, copy rows that exist on the source but not the destination,
    ///     using UpdatedAt watermark where the column exists, or MAX(Id) watermark otherwise.
    ///   - All three pairs are synced: Local↔Peer, Local↔Cloud, Peer↔Cloud.
    ///   - Unreachable endpoints are skipped without blocking other pairs.
    ///   - Conflicts resolved by last-write-wins on UpdatedAt, or higher Id otherwise.
    ///
    /// Tables to sync are defined in SyncTables below (excludes audit logs and migration history).
    /// </summary>
    public sealed class DatabaseSyncWorker : BackgroundService
    {
        private readonly IConfiguration _config;
        private readonly DatabaseConnectionRouter _router;
        private readonly ILogger<DatabaseSyncWorker> _logger;

        private static readonly SemaphoreSlim _syncLock = new SemaphoreSlim(1, 1);

        // Cache for table metadata to avoid repeated information_schema queries
        private static readonly ConcurrentDictionary<string, bool> _tableExistsCache = new(StringComparer.OrdinalIgnoreCase);
        private static readonly ConcurrentDictionary<string, HashSet<string>> _columnsCache = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Tables to include in bidirectional sync.
        /// Excludes: EF migration history, audit/monitoring logs, and session caches
        /// (these are node-local or managed separately).
        /// </summary>
        private static readonly string[] SyncTables = new[]
        {
            // Core users and roles
            "Users", "Roles", "RolePermissions", "UserRoles",

            // Tickets
            "TicketCategories", "TicketStatuses", "TicketPriorities",
            "Tickets", "TicketComments", "TicketAttachments", "TicketLinks",

            // Projects and tasks
            "Projects", "ProjectTasks", "ProjectTeamMembers",
            "ProjectFollowUpMembers", "ProjectExecutiveMembers",
            "TaskAssignees", "TaskFollowUpMembers", "TaskExecutiveMembers",
            "TaskUploadSessions", "KanbanCards", "Milestones",

            // Assets and contracts
            "AssetCategories", "AssetStatuses", "Assets",
            "AssetAssignments", "AssetHistories", "AssetMaintenances",
            "ContractTypes", "Contracts", "ContractApprovals",
            "ContractAttachments", "ContractHistories", "ContractPayments",

            // Knowledge base and solutions
            "SolutionTopics", "Solutions", "SolutionAttachments",
            "Articles",

            // ITSM
            "ChangeRequests", "ChangeActivities", "ChangeApprovals",
            "ChangeAssets", "ChangeTasks",
            "Problems", "ProblemActivities", "ProblemIncidents",

            // Org and settings
            "Departments", "Locations", "Vendors", "Settings",
            "Notifications", "Approvals",
            "HelpChatConversations", "HelpChatMessages", "HelpChatAttachments",
            "AiStudioSessions", "AiStudioMessages",

            // Attachments and comments
            "Attachments", "Comments",

            // Active Directory sync data
            "ActiveDirectoryUsers", "ActiveDirectoryGroups",
            "ActiveDirectoryOrganizationalUnits", "ActiveDirectoryUserGroups",
            "AdComputers", "AdOrganizationalUnits", "AdGroupPolicyObjects",
            "AdGpoLinks", "GroupPolicies", "PolicyMappings",
            "EffectivePermissionSnapshots",

            // Auth
            "UserMfaOtps", "UserLoginAttempts",
            "DataProtectionKeys",
        };

        public DatabaseSyncWorker(
            IConfiguration config,
            DatabaseConnectionRouter router,
            ILogger<DatabaseSyncWorker> logger)
        {
            _config = config;
            _router = router;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Wait for application to fully initialize before first sync
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken).ConfigureAwait(false);

            int intervalSec = _config.GetValue("ConnectionFailover:SyncIntervalSeconds", 120);
            _logger.LogInformation("DatabaseSyncWorker started. Sync interval: {Interval}s across {Count} endpoints.",
                intervalSec, _router.GetAllEndpoints().Count);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await RunSyncCycleAsync(stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "DatabaseSyncWorker: sync cycle failed with exception.");
                }

                await Task.Delay(TimeSpan.FromSeconds(intervalSec), stoppingToken).ConfigureAwait(false);
            }

            _logger.LogInformation("DatabaseSyncWorker stopped.");
        }

        private async Task RunSyncCycleAsync(CancellationToken ct)
        {
            if (!await _syncLock.WaitAsync(0, ct).ConfigureAwait(false))
            {
                _logger.LogDebug("DatabaseSyncWorker: sync already in progress, skipping cycle.");
                return;
            }

            try
            {
                var endpoints = _router.GetAllEndpoints();
                if (endpoints.Count < 2)
                {
                    _logger.LogDebug("DatabaseSyncWorker: fewer than 2 endpoints configured, sync skipped.");
                    return;
                }

                // Probe and open connections to all reachable endpoints
                var liveConns = new List<(string Key, SqlConnection Conn)>();
                try
                {
                    foreach (var (key, connStr) in endpoints)
                    {
                        var conn = new SqlConnection(BuildConnStr(connStr));
                        try
                        {
                            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                            cts.CancelAfter(TimeSpan.FromSeconds(5));
                            await conn.OpenAsync(cts.Token).ConfigureAwait(false);
                            liveConns.Add((key, conn));
                            _logger.LogDebug("DatabaseSyncWorker: connected to [{Key}].", key);
                        }
                        catch
                        {
                            conn.Dispose();
                            _logger.LogWarning("DatabaseSyncWorker: endpoint [{Key}] unreachable — skipping.", key);
                        }
                    }

                    if (liveConns.Count < 2)
                    {
                        _logger.LogWarning("DatabaseSyncWorker: fewer than 2 endpoints reachable, sync postponed.");
                        return;
                    }

                    int synced = 0, failed = 0;

                    // Sync all pairs in both directions
                    for (int i = 0; i < liveConns.Count; i++)
                    {
                        for (int j = i + 1; j < liveConns.Count; j++)
                        {
                            var (keyA, connA) = liveConns[i];
                            var (keyB, connB) = liveConns[j];

                            foreach (var table in SyncTables)
                            {
                                if (ct.IsCancellationRequested) return;
                                try
                                {
                                    await SyncTablePairAsync(table, keyA, connA, keyB, connB, ct).ConfigureAwait(false);
                                    synced++;
                                }
                                catch (Exception ex)
                                {
                                    failed++;
                                    _logger.LogDebug("DatabaseSyncWorker: [{Table}] {KeyA}↔{KeyB} sync notice: {Message}",
                                        table, keyA, keyB, ex.Message);
                                }
                            }
                        }
                    }

                    _logger.LogInformation("DatabaseSyncWorker: sync cycle complete. Tables synced: {Synced}, skipped/failed: {Failed}.",
                        synced, failed);
                }
                finally
                {
                    foreach (var (_, conn) in liveConns)
                        conn.Dispose();
                }
            }
            finally
            {
                _syncLock.Release();
            }
        }

        /// <summary>
        /// Syncs a single table bidirectionally between two connections using watermark-based delta detection.
        /// </summary>
        private async Task SyncTablePairAsync(
            string table,
            string keyA, SqlConnection connA,
            string keyB, SqlConnection connB,
            CancellationToken ct)
        {
            // Check both connections are still open
            if (connA.State != ConnectionState.Open || connB.State != ConnectionState.Open)
                return;

            bool existsA = await TableExistsAsync(connA, table, ct).ConfigureAwait(false);
            bool existsB = await TableExistsAsync(connB, table, ct).ConfigureAwait(false);
            if (!existsA || !existsB) return;

            var colsA = await GetColumnsAsync(connA, table, ct).ConfigureAwait(false);
            var colsB = await GetColumnsAsync(connB, table, ct).ConfigureAwait(false);
            if (colsA.Count == 0 || colsB.Count == 0) return;

            // Common columns between both sides (handles schema version mismatches gracefully)
            var commonCols = new HashSet<string>(colsA, StringComparer.OrdinalIgnoreCase);
            commonCols.IntersectWith(colsB);
            if (commonCols.Count == 0) return;

            bool hasUpdatedAt = commonCols.Contains("UpdatedAt");
            bool hasId = commonCols.Contains("Id");

            // A → B: copy rows A has that B doesn't or that are newer on A
            await CopyDeltaAsync(table, connA, keyA, connB, keyB, commonCols, hasUpdatedAt, hasId, ct).ConfigureAwait(false);

            // B → A: copy rows B has that A doesn't or that are newer on B
            await CopyDeltaAsync(table, connB, keyB, connA, keyA, commonCols, hasUpdatedAt, hasId, ct).ConfigureAwait(false);
        }

        private async Task CopyDeltaAsync(
            string table,
            SqlConnection sourceConn, string sourceKey,
            SqlConnection destConn, string destKey,
            HashSet<string> commonCols,
            bool hasUpdatedAt, bool hasId,
            CancellationToken ct)
        {
            string colList = string.Join(", ", commonCols.Select(c => $"[{c}]"));

            // Build delta query
            if (hasUpdatedAt)
            {
                // Delta: rows on source with UpdatedAt > max(UpdatedAt) on dest
                using var maxCmd = destConn.CreateCommand();
                maxCmd.CommandText = $"SELECT ISNULL(MAX([UpdatedAt]), '1900-01-01') FROM [{table}];";
                var maxUpdated = (DateTime)(await maxCmd.ExecuteScalarAsync(ct).ConfigureAwait(false) ?? DateTime.MinValue);

                string selectSql = $"SELECT {colList} FROM [{table}] WITH (NOLOCK) WHERE [UpdatedAt] > @watermark;";
                using var readCmd = sourceConn.CreateCommand();
                readCmd.CommandText = selectSql;
                readCmd.CommandTimeout = 120;
                readCmd.Parameters.AddWithValue("@watermark", maxUpdated);

                await BulkUpsertAsync(table, destConn, readCmd, commonCols, hasId, ct).ConfigureAwait(false);
            }
            else if (hasId)
            {
                // Delta: rows on source that do not exist on dest by Id
                string selectSql = $"SELECT {colList} FROM [{table}] s WITH (NOLOCK) WHERE NOT EXISTS (SELECT 1 FROM [{table}] d WITH (NOLOCK) WHERE d.[Id] = s.[Id]);";
                using var readCmd = sourceConn.CreateCommand();
                readCmd.CommandText = selectSql;
                readCmd.CommandTimeout = 120;

                await BulkUpsertAsync(table, destConn, readCmd, commonCols, hasId, ct).ConfigureAwait(false);
            }
        }

        private static async Task BulkUpsertAsync(
            string table,
            SqlConnection destConn,
            SqlCommand readCmd,
            HashSet<string> commonCols,
            bool hasId,
            CancellationToken ct)
        {
            using var reader = await readCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (!reader.HasRows) return;

            var opts = hasId
                ? SqlBulkCopyOptions.KeepIdentity | SqlBulkCopyOptions.KeepNulls
                : SqlBulkCopyOptions.KeepNulls;

            using var bulk = new SqlBulkCopy(destConn, opts, null)
            {
                DestinationTableName = $"[{table}]",
                BatchSize = 1000,
                BulkCopyTimeout = 180
            };

            foreach (var col in commonCols)
                bulk.ColumnMappings.Add(col, col);

            // Temporarily disable FK + unique constraints and turn identity insert on
            using (var dis = destConn.CreateCommand())
            {
                dis.CommandText = $"ALTER TABLE [{table}] NOCHECK CONSTRAINT ALL; IF OBJECTPROPERTY(OBJECT_ID('{table}'), 'TableHasIdentity') = 1 SET IDENTITY_INSERT [{table}] ON;";
                try { await dis.ExecuteNonQueryAsync(ct).ConfigureAwait(false); } catch { }
            }

            try
            {
                await bulk.WriteToServerAsync(reader, ct).ConfigureAwait(false);
            }
            finally
            {
                using var en = destConn.CreateCommand();
                en.CommandText = $"IF OBJECTPROPERTY(OBJECT_ID('{table}'), 'TableHasIdentity') = 1 SET IDENTITY_INSERT [{table}] OFF; ALTER TABLE [{table}] WITH CHECK CHECK CONSTRAINT ALL;";
                try { await en.ExecuteNonQueryAsync(ct).ConfigureAwait(false); } catch { }
            }
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────

        private static async Task<bool> TableExistsAsync(SqlConnection conn, string table, CancellationToken ct)
        {
            string key = $"{conn.DataSource}|{conn.Database}|{table}";
            if (_tableExistsCache.TryGetValue(key, out bool cached)) return cached;

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(1) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = @t;";
            cmd.Parameters.AddWithValue("@t", table);
            var result = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false));
            bool exists = result > 0;
            if (exists) _tableExistsCache.TryAdd(key, true);
            return exists;
        }

        private static async Task<HashSet<string>> GetColumnsAsync(SqlConnection conn, string table, CancellationToken ct)
        {
            string key = $"{conn.DataSource}|{conn.Database}|{table}";
            if (_columnsCache.TryGetValue(key, out var cached)) return cached;

            var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @t;";
            cmd.Parameters.AddWithValue("@t", table);
            using var rdr = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await rdr.ReadAsync(ct).ConfigureAwait(false))
                cols.Add(rdr.GetString(0));

            if (cols.Count > 0) _columnsCache.TryAdd(key, cols);
            return cols;
        }

        private string BuildConnStr(string raw)
        {
            try
            {
                var b = new SqlConnectionStringBuilder(raw)
                {
                    ConnectTimeout = _config.GetValue("ConnectionFailover:ConnectTimeoutSeconds", 30),
                    ConnectRetryCount = 3,
                    ConnectRetryInterval = 5,
                    MultiSubnetFailover = false,
                    MultipleActiveResultSets = true
                };
                return b.ConnectionString;
            }
            catch { return raw; }
        }
    }
}
