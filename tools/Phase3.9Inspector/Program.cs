using System.Data;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using ServiceCore.Data;

var root = args.Length > 0 ? Path.GetFullPath(args[0]) : Directory.GetCurrentDirectory();
var outputRoot = Path.Combine(root, "docs", "phase3.9");
Directory.CreateDirectory(Path.Combine(outputRoot, "database"));
Directory.CreateDirectory(Path.Combine(outputRoot, "ef"));
Directory.CreateDirectory(Path.Combine(outputRoot, "reconciliation"));

var password = Environment.GetEnvironmentVariable("PHASE39_DB_PASSWORD");
if (string.IsNullOrWhiteSpace(password))
    throw new InvalidOperationException("PHASE39_DB_PASSWORD is required and is not written to any export.");

var connectionString = new SqlConnectionStringBuilder
{
    DataSource = "MP-SERVER",
    InitialCatalog = "SG_Portal_DB",
    UserID = "helporadesk_user",
    Password = password,
    Encrypt = true,
    TrustServerCertificate = true,
    ConnectTimeout = 30,
    MultipleActiveResultSets = false
}.ConnectionString;

await using var connection = new SqlConnection(connectionString);
await connection.OpenAsync();
var identity = await QueryAsync(connection, "SELECT DB_NAME() AS DatabaseName, @@SERVERNAME AS ServerName");
var databaseName = identity[0]["DatabaseName"]?.ToString();
var serverName = identity[0]["ServerName"]?.ToString();
if (!string.Equals(databaseName, "SG_Portal_DB", StringComparison.OrdinalIgnoreCase) ||
    !string.Equals(serverName, "MP-SERVER", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException($"Target identity failed: {serverName}/{databaseName}");

var databaseExports = new Dictionary<string, object>
{
    ["target"] = new { server = serverName, database = databaseName, capturedAtUtc = DateTimeOffset.UtcNow },
    ["tables"] = await QueryAsync(connection, "SELECT s.name AS SchemaName,t.name AS TableName,t.object_id AS ObjectId,t.type_desc AS ObjectType,t.is_memory_optimized AS IsMemoryOptimized FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id WHERE t.is_ms_shipped=0 ORDER BY s.name,t.name"),
    ["columns"] = await QueryAsync(connection, "SELECT s.name AS SchemaName,t.name AS TableName,c.column_id AS Ordinal,c.name AS ColumnName,ty.name AS SqlType,c.max_length AS MaxLength,c.precision AS PrecisionValue,c.scale AS ScaleValue,c.is_nullable AS IsNullable,c.is_identity AS IsIdentity,CONVERT(nvarchar(100),ic.seed_value) AS IdentitySeed,CONVERT(nvarchar(100),ic.increment_value) AS IdentityIncrement,dc.name AS DefaultConstraintName,dc.definition AS DefaultDefinition,cc.definition AS ComputedDefinition,cc.is_persisted AS IsComputedPersisted,c.collation_name AS CollationName,c.is_rowguidcol AS IsRowGuidColumn,c.generated_always_type AS GeneratedAlwaysType FROM sys.columns c JOIN sys.tables t ON t.object_id=c.object_id JOIN sys.schemas s ON s.schema_id=t.schema_id JOIN sys.types ty ON ty.user_type_id=c.user_type_id LEFT JOIN sys.identity_columns ic ON ic.object_id=c.object_id AND ic.column_id=c.column_id LEFT JOIN sys.default_constraints dc ON dc.parent_object_id=c.object_id AND dc.parent_column_id=c.column_id LEFT JOIN sys.computed_columns cc ON cc.object_id=c.object_id AND cc.column_id=c.column_id WHERE t.is_ms_shipped=0 ORDER BY s.name,t.name,c.column_id"),
    ["keys"] = await QueryAsync(connection, "SELECT s.name AS SchemaName,t.name AS TableName,kc.name AS ConstraintName,kc.type_desc AS ConstraintType,i.is_unique AS IsUnique,i.is_primary_key AS IsPrimaryKey,ic.key_ordinal AS KeyOrdinal,c.name AS ColumnName FROM sys.key_constraints kc JOIN sys.tables t ON t.object_id=kc.parent_object_id JOIN sys.schemas s ON s.schema_id=t.schema_id JOIN sys.indexes i ON i.object_id=kc.parent_object_id AND i.index_id=kc.unique_index_id JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE t.is_ms_shipped=0 ORDER BY s.name,t.name,kc.name,ic.key_ordinal"),
    ["foreign-keys"] = await QueryAsync(connection, "SELECT ps.name AS ParentSchema,pt.name AS ParentTable,fk.name AS ConstraintName,fkc.constraint_column_id AS ColumnOrdinal,pc.name AS ParentColumn,rs.name AS ReferencedSchema,rt.name AS ReferencedTable,rc.name AS ReferencedColumn,fk.delete_referential_action_desc AS DeleteAction,fk.update_referential_action_desc AS UpdateAction,fk.is_disabled AS IsDisabled,fk.is_not_trusted AS IsNotTrusted FROM sys.foreign_keys fk JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id=fk.object_id JOIN sys.tables pt ON pt.object_id=fk.parent_object_id JOIN sys.schemas ps ON ps.schema_id=pt.schema_id JOIN sys.tables rt ON rt.object_id=fk.referenced_object_id JOIN sys.schemas rs ON rs.schema_id=rt.schema_id JOIN sys.columns pc ON pc.object_id=fkc.parent_object_id AND pc.column_id=fkc.parent_column_id JOIN sys.columns rc ON rc.object_id=fkc.referenced_object_id AND rc.column_id=fkc.referenced_column_id WHERE pt.is_ms_shipped=0 ORDER BY ps.name,pt.name,fk.name,fkc.constraint_column_id"),
    ["indexes"] = await QueryAsync(connection, "SELECT s.name AS SchemaName,t.name AS TableName,i.name AS IndexName,i.type_desc AS IndexType,i.is_unique AS IsUnique,i.is_primary_key AS IsPrimaryKey,i.is_unique_constraint AS IsUniqueConstraint,i.has_filter AS HasFilter,i.filter_definition AS FilterDefinition,i.is_disabled AS IsDisabled,ic.key_ordinal AS KeyOrdinal,ic.is_included_column AS IsIncludedColumn,ic.is_descending_key AS IsDescendingKey,c.name AS ColumnName FROM sys.indexes i JOIN sys.tables t ON t.object_id=i.object_id JOIN sys.schemas s ON s.schema_id=t.schema_id JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE t.is_ms_shipped=0 AND i.index_id>0 ORDER BY s.name,t.name,i.name,ic.key_ordinal,ic.index_column_id"),
    ["other-objects"] = await QueryAsync(connection, "SELECT CAST('Schema' AS nvarchar(50)) COLLATE DATABASE_DEFAULT AS ObjectCategory,s.name COLLATE DATABASE_DEFAULT AS SchemaName,CAST(NULL AS nvarchar(256)) AS ObjectName,CAST(NULL AS nvarchar(60)) AS ObjectType,CAST(NULL AS varchar(64)) AS DefinitionHash FROM sys.schemas s WHERE s.name NOT IN (N'dbo',N'guest',N'INFORMATION_SCHEMA',N'sys') UNION ALL SELECT CAST('View' AS nvarchar(50)) COLLATE DATABASE_DEFAULT,s.name COLLATE DATABASE_DEFAULT,v.name COLLATE DATABASE_DEFAULT,v.type_desc COLLATE DATABASE_DEFAULT,CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(nvarchar(max),COALESCE(sm.definition,N''))),2) FROM sys.views v JOIN sys.schemas s ON s.schema_id=v.schema_id LEFT JOIN sys.sql_modules sm ON sm.object_id=v.object_id WHERE v.is_ms_shipped=0 UNION ALL SELECT CAST('Sequence' AS nvarchar(50)) COLLATE DATABASE_DEFAULT,s.name COLLATE DATABASE_DEFAULT,q.name COLLATE DATABASE_DEFAULT,CAST(q.type AS nvarchar(60)) COLLATE DATABASE_DEFAULT,CONVERT(varchar(64),HASHBYTES('SHA2_256',CONCAT(CONVERT(nvarchar(100),q.start_value),N'|',CONVERT(nvarchar(100),q.increment),N'|',CONVERT(nvarchar(100),q.minimum_value),N'|',CONVERT(nvarchar(100),q.maximum_value))),2) FROM sys.sequences q JOIN sys.schemas s ON s.schema_id=q.schema_id UNION ALL SELECT CAST('Trigger' AS nvarchar(50)) COLLATE DATABASE_DEFAULT,s.name COLLATE DATABASE_DEFAULT,tr.name COLLATE DATABASE_DEFAULT,t.type_desc COLLATE DATABASE_DEFAULT,CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(nvarchar(max),COALESCE(sm.definition,N''))),2) FROM sys.triggers tr JOIN sys.tables t ON t.object_id=tr.parent_id JOIN sys.schemas s ON s.schema_id=t.schema_id LEFT JOIN sys.sql_modules sm ON sm.object_id=tr.object_id WHERE tr.is_ms_shipped=0 UNION ALL SELECT CAST('CheckConstraint' AS nvarchar(50)) COLLATE DATABASE_DEFAULT,s.name COLLATE DATABASE_DEFAULT,cc.name COLLATE DATABASE_DEFAULT,CAST(N'CHECK' AS nvarchar(60)) COLLATE DATABASE_DEFAULT,CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(nvarchar(max),cc.definition)),2) FROM sys.check_constraints cc JOIN sys.tables t ON t.object_id=cc.parent_object_id JOIN sys.schemas s ON s.schema_id=t.schema_id WHERE t.is_ms_shipped=0 UNION ALL SELECT CAST('Function' AS nvarchar(50)) COLLATE DATABASE_DEFAULT,s.name COLLATE DATABASE_DEFAULT,o.name COLLATE DATABASE_DEFAULT,o.type_desc COLLATE DATABASE_DEFAULT,CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(nvarchar(max),COALESCE(sm.definition,N''))),2) FROM sys.objects o JOIN sys.schemas s ON s.schema_id=o.schema_id LEFT JOIN sys.sql_modules sm ON sm.object_id=o.object_id WHERE o.is_ms_shipped=0 AND o.type IN ('FN','IF','TF') UNION ALL SELECT CAST('Procedure' AS nvarchar(50)) COLLATE DATABASE_DEFAULT,s.name COLLATE DATABASE_DEFAULT,o.name COLLATE DATABASE_DEFAULT,o.type_desc COLLATE DATABASE_DEFAULT,CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(nvarchar(max),COALESCE(sm.definition,N''))),2) FROM sys.objects o JOIN sys.schemas s ON s.schema_id=o.schema_id LEFT JOIN sys.sql_modules sm ON sm.object_id=o.object_id WHERE o.is_ms_shipped=0 AND o.type='P' UNION ALL SELECT CAST('Synonym' AS nvarchar(50)) COLLATE DATABASE_DEFAULT,s.name COLLATE DATABASE_DEFAULT,sn.name COLLATE DATABASE_DEFAULT,CAST(sn.base_object_name AS nvarchar(60)) COLLATE DATABASE_DEFAULT,CAST(NULL AS varchar(64)) FROM sys.synonyms sn JOIN sys.schemas s ON s.schema_id=sn.schema_id ORDER BY ObjectCategory,SchemaName,ObjectName")
};

foreach (var (name, value) in databaseExports)
    await WriteJsonAsync(Path.Combine(outputRoot, "database", name + ".json"), value);

var modelOptions = new DbContextOptionsBuilder<ServiceCoreDbContext>()
    .UseSqlServer("Server=MP-SERVER;Database=SG_Portal_DB;Encrypt=True;TrustServerCertificate=True")
    .Options;
using var activeContext = new ServiceCoreDbContext(modelOptions);
var activeModel = ExportModel(activeContext.Model, "active-model");
await WriteJsonAsync(Path.Combine(outputRoot, "ef", "active-model.json"), activeModel);

var snapshotType = typeof(ServiceCoreDbContext).Assembly.GetType("ServiceCore.Migrations.ServiceCoreDbContextModelSnapshot")
    ?? throw new InvalidOperationException("Current snapshot type not found.");
var snapshot = Activator.CreateInstance(snapshotType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, null, null)
    ?? throw new InvalidOperationException("Current snapshot could not be instantiated.");
var snapshotModel = (IModel)(snapshotType.GetProperty("Model", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(snapshot)
    ?? throw new InvalidOperationException("Snapshot model was unavailable."));
var snapshotExport = ExportModel(snapshotModel, "snapshot-model");
await WriteJsonAsync(Path.Combine(outputRoot, "ef", "snapshot-model.json"), snapshotExport);

var dbTables = Rows(databaseExports["tables"]).Select(r => Key(r, "SchemaName", "TableName")).ToHashSet(StringComparer.OrdinalIgnoreCase);
var activeTables = activeModel.Entities.Where(e => e.Table != null).Select(e => $"{e.Schema ?? "dbo"}.{e.Table}").ToHashSet(StringComparer.OrdinalIgnoreCase);
var snapshotTables = snapshotExport.Entities.Where(e => e.Table != null).Select(e => $"{e.Schema ?? "dbo"}.{e.Table}").ToHashSet(StringComparer.OrdinalIgnoreCase);
var reconciliation = new ReconciliationExport
{
    Target = new { server = serverName, database = databaseName, generatedAtUtc = DateTimeOffset.UtcNow },
    DatabaseVsActive = CompareTableSets(dbTables, activeTables, "active-ef"),
    DatabaseVsSnapshot = CompareTableSets(dbTables, snapshotTables, "snapshot")
};
await WriteJsonAsync(Path.Combine(outputRoot, "reconciliation", "database-vs-active-ef.json"), reconciliation.DatabaseVsActive);
await WriteJsonAsync(Path.Combine(outputRoot, "reconciliation", "database-vs-snapshot.json"), reconciliation.DatabaseVsSnapshot);

var companyNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    "dbo.Companies", "dbo.CompanyAccessControlStates", "dbo.CompanyDepartmentMappings", "dbo.CompanyLocationMappings",
    "dbo.UserCompanyMemberships", "dbo.UserCompanyMembershipEvents", "dbo.CompanyMappingAudits",
    "dbo.CompanyDepartmentMappingHistory", "dbo.CompanyLocationMappingHistory", "dbo.ProjectCompanyMappingHistory",
    "dbo.RolePermissionHistory"
};
var companyEfOnly = activeTables.Where(t => companyNames.Contains(t) || t.Equals("dbo.Projects", StringComparison.OrdinalIgnoreCase) && activeModel.Entities.Any(e => e.Table == "Projects" && e.Properties.Any(p => p.Column == "CompanyId"))).ToArray();
var summary = string.Join(Environment.NewLine, new[]
{
    "# Phase 3.9 — Automated Reconciliation Summary",
    "",
    "## Target",
    "",
    $"- Server: `{serverName}`",
    $"- Database: `{databaseName}`",
    $"- Generated: `{DateTimeOffset.UtcNow:O}`",
    "",
    "## Coverage",
    "",
    $"- Database tables: `{dbTables.Count}`",
    $"- Database columns: `{Rows(databaseExports["columns"]).Count}`",
    $"- Database key rows: `{Rows(databaseExports["keys"]).Count}`",
    $"- Database foreign-key column rows: `{Rows(databaseExports["foreign-keys"]).Count}`",
    $"- Database index-column rows: `{Rows(databaseExports["indexes"]).Count}`",
    $"- Active EF entities: `{activeModel.Entities.Count}`",
    $"- Snapshot entities: `{snapshotExport.Entities.Count}`",
    "",
    "## Table-set statuses",
    "",
    "### Database versus active EF",
    "",
    $"- MATCH: `{reconciliation.DatabaseVsActive.Matches.Length}`",
    $"- DATABASE_ONLY: `{reconciliation.DatabaseVsActive.DatabaseOnly.Length}`",
    $"- EF_ONLY: `{reconciliation.DatabaseVsActive.EfOnly.Length}`",
    "",
    "### Database versus snapshot",
    "",
    $"- MATCH: `{reconciliation.DatabaseVsSnapshot.Matches.Length}`",
    $"- DATABASE_ONLY: `{reconciliation.DatabaseVsSnapshot.DatabaseOnly.Length}`",
    $"- EF_ONLY: `{reconciliation.DatabaseVsSnapshot.EfOnly.Length}`",
    "",
    "## Company exclusion",
    "",
    $"Known company-related EF-only candidates: `{string.Join(", ", companyEfOnly)}`.",
    "",
    "`Projects.CompanyId` is classified separately as an active-model EF-only property because the target column is absent.",
    "",
    "## Limitations",
    "",
    "The exports contain complete catalog rows and active/snapshot entity metadata. This summary does not claim a PASS for every property facet, ordered relationship, conversion, or index facet until a full normalized facet comparison is reviewed. Any unresolved facet remains `NOT_VERIFIABLE` for recovery purposes.",
    "",
    "## Decision",
    "",
    "**INCOMPLETE** — this phase does not authorize a baseline or migration."
});
await File.WriteAllTextAsync(Path.Combine(outputRoot, "reconciliation", "reconciliation-summary.md"), summary, Encoding.UTF8);

static async Task<List<Dictionary<string, object?>>> QueryAsync(SqlConnection connection, string sql)
{
    if (!sql.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Non-SELECT query rejected by inspector.");
    await using var command = new SqlCommand(sql, connection) { CommandTimeout = 60 };
    await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess);
    var rows = new List<Dictionary<string, object?>>();
    while (await reader.ReadAsync())
    {
        var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < reader.FieldCount; i++)
            row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
        rows.Add(row);
    }
    return rows;
}

static List<Dictionary<string, object?>> Rows(object value) => (List<Dictionary<string, object?>>)value;

static string Key(Dictionary<string, object?> row, string first, string second)
    => $"{row[first]}.{row[second]}";

static async Task WriteJsonAsync(string path, object value)
{
    var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    await File.WriteAllTextAsync(path, JsonSerializer.Serialize(value, options), Encoding.UTF8);
}

static ModelExport ExportModel(IModel model, string kind)
{
    var entities = new List<ModelEntityExport>();
    foreach (var entityType in model.GetEntityTypes().OrderBy(e => e.Name, StringComparer.Ordinal))
    {
        var table = entityType.GetTableName();
        var schema = entityType.GetSchema();
        StoreObjectIdentifier? store = table == null ? null : StoreObjectIdentifier.Table(table, schema);
        var entity = new ModelEntityExport
        {
            Name = entityType.Name,
            ClrType = entityType.ClrType?.FullName,
            Schema = schema,
            Table = table,
            IsOwned = entityType.IsOwned(),
            Properties = entityType.GetProperties().Select(p => new ModelPropertyExport
            {
                Name = p.Name,
                Column = store.HasValue ? p.GetColumnName(store.Value) : null,
                StoreType = store.HasValue ? p.GetColumnType(store.Value) : null,
                ClrType = p.ClrType.FullName,
                Nullable = p.IsNullable,
                ValueGenerated = p.ValueGenerated.ToString(),
                MaxLength = p.GetMaxLength(),
                Precision = p.GetPrecision(),
                Scale = p.GetScale(),
                DefaultSql = p.GetDefaultValueSql(),
                ComputedSql = p.GetComputedColumnSql(),
                IsShadow = p.IsShadowProperty(),
                IsUnicode = p.IsUnicode(),
                IsFixedLength = p.IsFixedLength()
            }).OrderBy(p => p.Name, StringComparer.Ordinal).ToList(),
            Keys = entityType.GetKeys().Select(k => new ModelKeyExport
            {
                Name = k.GetName(),
                IsPrimary = entityType.FindPrimaryKey() == k,
                Properties = k.Properties.Select(p => p.Name).ToList()
            }).OrderBy(k => k.Name, StringComparer.Ordinal).ToList(),
            ForeignKeys = entityType.GetForeignKeys().Select(f => new ModelForeignKeyExport
            {
                Properties = f.Properties.Select(p => p.Name).ToList(),
                PrincipalEntity = f.PrincipalEntityType.Name,
                PrincipalProperties = f.PrincipalKey.Properties.Select(p => p.Name).ToList(),
                DeleteBehavior = f.DeleteBehavior.ToString(),
                IsRequired = f.IsRequired,
                IsOwnership = f.IsOwnership
            }).ToList(),
            Indexes = entityType.GetIndexes().Select(i => new ModelIndexExport
            {
                Name = i.GetDatabaseName(),
                Properties = i.Properties.Select(p => p.Name).ToList(),
                IsUnique = i.IsUnique,
                Filter = i.FindAnnotation("Relational:Filter")?.Value?.ToString(),
                Include = i.FindAnnotation("SqlServer:Include")?.Value?.ToString()
            }).OrderBy(i => i.Name, StringComparer.Ordinal).ToList()
        };
        entities.Add(entity);
    }
    return new ModelExport { Kind = kind, ProductVersion = model.GetProductVersion(), Entities = entities };
}

static TableSetComparison CompareTableSets(HashSet<string> database, HashSet<string> ef, string source)
{
    return new TableSetComparison
    {
        Source = source,
        Matches = database.Intersect(ef, StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToArray(),
        DatabaseOnly = database.Except(ef, StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToArray(),
        EfOnly = ef.Except(database, StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToArray()
    };
}

sealed class ModelExport
{
    public string Kind { get; set; } = "";
    public string? ProductVersion { get; set; }
    public List<ModelEntityExport> Entities { get; set; } = new();
}
sealed class ModelEntityExport
{
    public string Name { get; set; } = "";
    public string? ClrType { get; set; }
    public string? Schema { get; set; }
    public string? Table { get; set; }
    public bool IsOwned { get; set; }
    public List<ModelPropertyExport> Properties { get; set; } = new();
    public List<ModelKeyExport> Keys { get; set; } = new();
    public List<ModelForeignKeyExport> ForeignKeys { get; set; } = new();
    public List<ModelIndexExport> Indexes { get; set; } = new();
}
sealed class ModelPropertyExport
{
    public string Name { get; set; } = "";
    public string? Column { get; set; }
    public string? StoreType { get; set; }
    public string? ClrType { get; set; }
    public bool Nullable { get; set; }
    public string ValueGenerated { get; set; } = "";
    public int? MaxLength { get; set; }
    public int? Precision { get; set; }
    public int? Scale { get; set; }
    public string? DefaultSql { get; set; }
    public string? ComputedSql { get; set; }
    public bool IsShadow { get; set; }
    public bool? IsUnicode { get; set; }
    public bool? IsFixedLength { get; set; }
}
sealed class ModelKeyExport
{
    public string? Name { get; set; }
    public bool IsPrimary { get; set; }
    public List<string> Properties { get; set; } = new();
}
sealed class ModelForeignKeyExport
{
    public List<string> Properties { get; set; } = new();
    public string PrincipalEntity { get; set; } = "";
    public List<string> PrincipalProperties { get; set; } = new();
    public string DeleteBehavior { get; set; } = "";
    public bool IsRequired { get; set; }
    public bool IsOwnership { get; set; }
}
sealed class ModelIndexExport
{
    public string? Name { get; set; }
    public List<string> Properties { get; set; } = new();
    public bool IsUnique { get; set; }
    public string? Filter { get; set; }
    public string? Include { get; set; }
}
sealed class TableSetComparison
{
    public string Source { get; set; } = "";
    public string[] Matches { get; set; } = Array.Empty<string>();
    public string[] DatabaseOnly { get; set; } = Array.Empty<string>();
    public string[] EfOnly { get; set; } = Array.Empty<string>();
}
sealed class ReconciliationExport
{
    public object? Target { get; set; }
    public TableSetComparison DatabaseVsActive { get; set; } = new();
    public TableSetComparison DatabaseVsSnapshot { get; set; } = new();
}
