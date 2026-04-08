# ADRA Database Scripts

SQL Server scripts for the ADRA (Autonomous Database Reliability Agent) metadata database.

---

## ?? Folder Structure

```
Agent.Database/
??? schema/                      # Table definitions
?   ??? 000_Initialize.sql       # Master initialization script
?   ??? 001_PendingActions.sql   # AI proposals table
?   ??? 002_ExecutionLogs.sql    # Execution audit trail
?   ??? 003_PerformanceMetrics.sql # Performance data
?   ??? 004_AgentThoughts.sql    # Agent reasoning traces
?   ??? 005_AuditLog.sql         # Compliance audit log
??? stored-procedures/           # T-SQL procedures
?   ??? sp_GetTopExpensiveQueries.sql
?   ??? sp_GetTableSchema.sql
??? views/                       # Database views (future)
??? migrations/                  # DbUp migrations (future)
??? seed-data/                   # Test data
    ??? 001_SampleProposals.sql
```

---

## ?? Quick Start

### **1. Create Database and Tables**

Open SQL Server Management Studio (SSMS) and run:

```sql
-- Option A: Run initialization script
:r C:\GitHub\gauravpal4\ADRA\src\Agent.Database\schema\000_Initialize.sql

-- Option B: Run scripts individually in order
-- (Make sure to run from the schema folder for relative paths to work)
```

Or use `sqlcmd`:

```powershell
cd C:\GitHub\gauravpal4\ADRA\src\Agent.Database\schema
sqlcmd -S localhost -E -i 000_Initialize.sql
```

### **2. Create Stored Procedures**

```sql
-- On production database
USE master; -- Or your production database name
GO

:r C:\GitHub\gauravpal4\ADRA\src\Agent.Database\stored-procedures\sp_GetTopExpensiveQueries.sql
:r C:\GitHub\gauravpal4\ADRA\src\Agent.Database\stored-procedures\sp_GetTableSchema.sql
```

### **3. Load Seed Data (Optional)**

```sql
USE ADRAMetadata;
GO

:r C:\GitHub\gauravpal4\ADRA\src\Agent.Database\seed-data\001_SampleProposals.sql
```

---

## ?? Database Schema

### **Tables**

| Table | Primary Key | Foreign Keys | Indexes | Purpose |
|-------|-------------|--------------|---------|---------|
| **PendingActions** | Id (INT) | - | 3 | AI-generated proposals |
| **ExecutionLogs** | Id (INT) | ProposalId | 3 | TSQL execution audit |
| **PerformanceMetrics** | Id (INT) | ProposalId | 3 | Before/after metrics |
| **AgentThoughts** | Id (BIGINT) | ProposalId (nullable) | 4 | Agent reasoning traces |
| **AuditLog** | Id (BIGINT) | - | 4 | Compliance logging |

**Total**: 5 tables, 17 indexes, 3 foreign keys

---

## ?? Key Tables

### **PendingActions**

Stores AI-generated optimization proposals.

**Key Columns:**
- `TsqlCode` - SQL to execute
- `Reasoning` - AI explanation
- `RollbackSql` - How to undo
- `RiskLevel` - LOW, MEDIUM, HIGH
- `Status` - pending ? approved ? executed ? rolled_back
- `EstimatedImpact` - Expected performance gain

**Lifecycle:**
```
pending ? approved ? executed ? [verified or rolled_back]
           ?
        rejected
```

**Indexes:**
- `IX_PendingActions_Status` - Fast filtering by status
- `IX_PendingActions_CreatedAt` - Recent proposals
- `IX_PendingActions_RiskLevel` - Filter by risk

---

### **ExecutionLogs**

Audit trail of all TSQL executions.

**Key Columns:**
- `ProposalId` - Links to PendingActions
- `Phase` - "proposal" or "rollback"
- `TsqlExecuted` - Actual SQL run
- `DurationMs` - Computed column (persisted)
- `IsSuccess` - Execution result
- `ErrorMessage` - If failed

**Indexes:**
- `IX_ExecutionLogs_ProposalId` - All executions for a proposal
- `IX_ExecutionLogs_StartedAt` - Recent executions
- `IX_ExecutionLogs_Phase_IsSuccess` - Filter by success/failure

---

### **PerformanceMetrics**

Before/after performance comparison.

**Key Columns:**
- `ProposalId` - Links to PendingActions
- `Phase` - "baseline" (before) or "current" (after)
- `CpuTimeMs` - CPU time in milliseconds
- `LogicalReads` - Pages read from buffer cache
- `DurationMs` - Total query duration
- `ExecutionCount` - Number of query runs
- `QueryPlan` - XML execution plan

**Indexes:**
- `IX_PerformanceMetrics_ProposalId_Phase` - Compare baseline vs current
- `IX_PerformanceMetrics_CapturedAt` - Recent metrics
- `IX_PerformanceMetrics_QueryId` - Metrics for a specific query

---

### **AgentThoughts**

LangSmith-style agent reasoning traces.

**Key Columns:**
- `ProposalId` - Optional link to proposal
- `AgentName` - DBA, Safety, or Orchestrator
- `ThoughtType` - observation, thought, action, validation
- `Content` - Human-readable reasoning
- `Metadata` - JSON for additional context

**Indexes:**
- `IX_AgentThoughts_ProposalId` - Thoughts for a proposal (filtered)
- `IX_AgentThoughts_Timestamp` - Recent thoughts
- `IX_AgentThoughts_AgentName` - Filter by agent
- `IX_AgentThoughts_ThoughtType` - Filter by type

---

### **AuditLog**

Immutable compliance audit trail.

**Key Columns:**
- `EntityType` - What was changed (PendingAction, etc.)
- `EntityId` - ID of the entity
- `Action` - Created, Approved, Executed, RolledBack
- `PerformedBy` - User email
- `OldValue` / `NewValue` - JSON snapshots
- `IpAddress` - Client IP
- `UserAgent` - Browser/app

**Indexes:**
- `IX_AuditLog_EntityType_EntityId` - Audit trail for an entity
- `IX_AuditLog_Timestamp` - Recent audit logs
- `IX_AuditLog_PerformedBy` - Actions by user
- `IX_AuditLog_Action` - Filter by action type

---

## ?? Stored Procedures

### **sp_GetTopExpensiveQueries**

Queries DMVs to get the most expensive queries.

**Parameters:**
- `@SortBy VARCHAR(20) = 'cpu'` - Sort by 'cpu', 'reads', or 'duration'
- `@TopN INT = 10` - Number of queries to return

**Usage:**
```sql
-- Get top 5 queries by CPU time
EXEC sp_GetTopExpensiveQueries @SortBy = 'cpu', @TopN = 5;

-- Get top 10 queries by logical reads
EXEC sp_GetTopExpensiveQueries @SortBy = 'reads', @TopN = 10;
```

**Returns:**
- QueryId (MD5 hash)
- QueryText
- TotalCpuTimeMs, AvgCpuTimeMs
- TotalLogicalReads, AvgLogicalReads
- TotalDurationMs, AvgDurationMs
- ExecutionCount
- ExecutionPlan (XML)
- LastExecuted

---

### **sp_GetTableSchema**

Gets detailed schema information for a table.

**Parameters:**
- `@TableName NVARCHAR(256)` - Table name (with or without schema)

**Usage:**
```sql
EXEC sp_GetTableSchema 'dbo.Orders';
EXEC sp_GetTableSchema 'Products'; -- Assumes dbo schema
```

**Returns 3 Result Sets:**

1. **Columns:**
   - ColumnName, DataType, MaxLength
   - IsNullable, IsIdentity, IsPrimaryKey

2. **Indexes:**
   - IndexName, IndexType (CLUSTERED, NONCLUSTERED)
   - Columns, IsUnique

3. **Size:**
   - DataSizeMB (decimal)
   - RowCount (bigint)

---

## ?? Connection Strings

Update `appsettings.json` in the backend:

```json
{
  "ConnectionStrings": {
    "Production": "Server=localhost;Database=YourProductionDB;Integrated Security=True;TrustServerCertificate=True;",
    "Metadata": "Server=localhost;Database=ADRAMetadata;Integrated Security=True;TrustServerCertificate=True;"
  }
}
```

Or use SQL authentication:

```json
{
  "ConnectionStrings": {
    "Production": "Server=localhost;Database=YourProductionDB;User Id=sa;Password=YourPassword;TrustServerCertificate=True;",
    "Metadata": "Server=localhost;Database=ADRAMetadata;User Id=sa;Password=YourPassword;TrustServerCertificate=True;"
  }
}
```

---

## ?? Testing the Database

### **1. Verify Tables Created**

```sql
USE ADRAMetadata;
GO

SELECT 
    t.name AS TableName,
    i.name AS IndexName,
    i.type_desc AS IndexType
FROM sys.tables t
LEFT JOIN sys.indexes i ON t.object_id = i.object_id
WHERE t.name IN ('PendingActions', 'ExecutionLogs', 'PerformanceMetrics', 'AgentThoughts', 'AuditLog')
ORDER BY t.name, i.index_id;
```

### **2. Check Foreign Keys**

```sql
SELECT 
    fk.name AS ForeignKeyName,
    OBJECT_NAME(fk.parent_object_id) AS TableName,
    COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS ColumnName,
    OBJECT_NAME(fk.referenced_object_id) AS ReferencedTable
FROM sys.foreign_keys fk
INNER JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
WHERE OBJECT_NAME(fk.parent_object_id) IN ('ExecutionLogs', 'PerformanceMetrics', 'AgentThoughts');
```

### **3. Query Seed Data**

```sql
-- Count proposals by status
SELECT Status, COUNT(*) AS Count
FROM PendingActions
GROUP BY Status;

-- View all proposals
SELECT 
    Id, 
    LEFT(TsqlCode, 50) AS TsqlPreview,
    RiskLevel, 
    Status, 
    CreatedAt
FROM PendingActions
ORDER BY CreatedAt DESC;

-- View agent thoughts
SELECT 
    AgentName, 
    ThoughtType, 
    Content, 
    Timestamp
FROM AgentThoughts
ORDER BY Timestamp DESC;
```

---

## ?? Maintenance

### **Backup Database**

```sql
BACKUP DATABASE ADRAMetadata
TO DISK = 'C:\Backups\ADRAMetadata.bak'
WITH COMPRESSION;
```

### **Restore Database**

```sql
RESTORE DATABASE ADRAMetadata
FROM DISK = 'C:\Backups\ADRAMetadata.bak'
WITH REPLACE;
```

### **Cleanup Old Data**

```sql
-- Delete agent thoughts older than 30 days
DELETE FROM AgentThoughts
WHERE Timestamp < DATEADD(DAY, -30, GETUTCDATE());

-- Archive audit logs older than 1 year
-- (Consider moving to separate archive table/database)
```

---

## ?? Security

### **Create Read-Only User**

```sql
USE ADRAMetadata;
GO

CREATE USER ADRAReader WITHOUT LOGIN;
ALTER ROLE db_datareader ADD MEMBER ADRAReader;
GO
```

### **Create Application User**

```sql
USE ADRAMetadata;
GO

CREATE USER ADRAApp WITH PASSWORD = 'YourStrongPassword';
ALTER ROLE db_datareader ADD MEMBER ADRAApp;
ALTER ROLE db_datawriter ADD MEMBER ADRAApp;
GO
```

---

## ?? Statistics

| Metric | Count |
|--------|-------|
| **Tables** | 5 |
| **Indexes** | 17 |
| **Foreign Keys** | 3 |
| **Check Constraints** | 6 |
| **Computed Columns** | 1 (DurationMs) |
| **Stored Procedures** | 2 |

---

## ?? Next Steps

1. ? Create database with `000_Initialize.sql`
2. ? Create stored procedures
3. ? Load seed data
4. ?? Update connection strings in backend
5. ?? Run backend: `dotnet run`
6. ?? Test API endpoints

---

**Database Version**: 1.0.0  
**Created**: April 7, 2026  
**Compatibility**: SQL Server 2019+
