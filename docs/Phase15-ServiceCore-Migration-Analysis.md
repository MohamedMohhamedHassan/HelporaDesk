# Phase 15 – ServiceCore Migration Analysis

## Static inventory: 37 local migrations; pending state unknown

DbContext: `ServiceCoreDbContext`. Migrations assembly: ServiceCore. Snapshot: `ServiceCore/Migrations/ServiceCoreDbContextModelSnapshot.cs`. Latest class: `20261209100000_AddAppendOnlyAccessHistorySafe`. No database history was read, so none of these can be declared pending or applied.

### Up-operation inventory

| Migration | Offline Up() operation summary | Review note |
|---|---|---|
| 20260204174352_InitialCreate | Creates initial tables and indexes | Only valid against known empty/baseline state; do not replay blindly. |
| 20260204175739_AddUserInvitationFields | Adds columns | Confirm absence and defaults first. |
| 20260204180425_AddIsActiveToUser | Adds column | Confirm absence and default semantics. |
| 20260204183948_AddTeamAndMultiAssign | Creates table; adds column | Adds relationships; verify existing shape. |
| 20260206111909_UpdateTicketSchema | Drops columns; renames column; creates/adds objects | Destructive/transforming risk; stop pending detailed data mapping. |
| 20260206125439_AddUserAuthentication | Alters/adds columns | Type/nullability transformation needs value compatibility review. |
| 20260206140101_AddTicketSLAFields | Adds column | Verify existing column/default. |
| 20260207200433_AddDepartments | Creates table | Verify table absent and relationships. |
| 20260207203531_AddRolePermissions | Creates table | Verify table absent and permission data source. |
| 20260210230607_AddAssetAndApprovalSystem | Alters/renames/adds/creates | Type and rename/value-preservation review required. |
| 20260210233155_AddRolesTable | Creates table | Verify existing role storage and table absence. |
| 20260211220935_AddSolutionsModule | Creates tables/indexes | Verify target objects. |
| 20260211222946_AddHierarchicalTicketCategories | Adds column/relationships | Verify defaults and existing category rows. |
| 20260212081517_AddContractModule | Creates tables/indexes | Verify objects and foreign keys. |
| 20260212082354_LinkAssetsAndProjectsToContracts | Adds columns/indexes/FKs | Existing values and FK validity require inspection. |
| 20260226192340_AddTicketLinking | Creates linking table/indexes | Verify objects. |
| 20260226194541_AddProblemManagement | Creates tables/indexes | Verify objects. |
| 20260226204205_AddChangeManagement | Creates tables/indexes | Verify objects. |
| 20260301210922_AddAssetToTicket | Adds FK column/index | Nullable/value/FK review. |
| 20260301215302_UpdateUserDeleteBehaviorFixed | Alters columns and FKs | Type/nullability and referential review. |
| 20260301220130_AddAssetToProblemFixed | Adds column/index/FK | Verify objects and referential validity. |
| 20260310204152_AddProjectTaskCreatedBy | Adds column/index/FK | Verify objects. |
| 20260315094234_AddLocationManagement | Renames column; creates/adds objects | Rename needs proof it preserves source values. |
| 20260316175745_AddAssetSpecs | Adds columns | Verify columns and value defaults. |
| 20260320220636_AddLocationToAllModels | Adds columns/indexes/FKs | Verify columns and existing row compatibility. |
| 20260320223057_AddSolutionLocation | Adds column/index/FK | Verify objects. |
| 20260321022319_AddLocationToAuditLogs | Adds columns/indexes/FKs | Audit history compatibility review. |
| 20260321023235_ExpandActivityLog | Adds columns/indexes/FKs | Existing records/default semantics review. |
| 20260416114615_AddMonitoringModule | Creates tables/indexes | Verify objects and existing monitoring records. |
| 20260416143332_UpdateMonitoringModuleV2 | Adds column | Verify existing shape/default. |
| 20260714130606_AddProjectCreatedAt_Clean | Adds column | Inspect migration SQL/default and old data semantics. |
| 20260714210500_AddProjectTaskUpdatedAtAndReportPermission | Adds columns; raw SQL updates dates and inserts permissions | Raw updates transform existing values; not approved for execution without row-level impact review. |
| 20260726190000_AddAIChatPermission | Raw SQL inserts permission rows idempotently | Data write; requires explicit mapping/impact review and exact target history. |
| 20260731145819_AddAiStudio | Creates tables/adds columns | Verify target objects and existing model compatibility. |
| 20260805080356_AddChunkedUploadModels | Creates tables/adds columns | Verify target objects and file-state compatibility. |
| 20261208220000_AddCompanyMappingFoundationSafe | Creates company/mapping/history tables; adds nullable Projects.CompanyId | Additive by source, but verify all objects absent and no conflicting schema. |
| 20261209100000_AddAppendOnlyAccessHistorySafe | Creates append-only history tables/indexes | Additive by source; verify absence and constraints. |

This is a source-level operation inventory, not a complete generated SQL review. `Down()` drop operations are rollback code and were not mistaken for `Up()` actions. Pending range cannot be known without the database history. Do not generate/apply a historical chain against the uncertain production baseline. Migration source was not changed.
