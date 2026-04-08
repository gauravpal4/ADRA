# ??? ADRA Data Model Specification

**Version**: 1.0  
**Last Updated**: 2024  
**Database**: SQL Server 2019+

---

## ?? Table of Contents

1. [Entity-Relationship Diagram](#entity-relationship-diagram)
2. [Database Schema](#database-schema)
3. [Table Definitions](#table-definitions)
4. [Indexes & Performance](#indexes--performance)
5. [Stored Procedures](#stored-procedures)
6. [Views](#views)
7. [Sample Queries](#sample-queries)

---

## ?? Entity-Relationship Diagram

```
???????????????????????????
?    PendingActions       ?
???????????????????????????
? Id (PK)                 ?????????
? TsqlCode                ?       ?
? Reasoning               ?       ?
? RollbackSql             ?       ?
? RiskLevel               ?       ?
? Status                  ?       ?
? TargetQuery             ?       ?
? ExecutionPlan (XML)     ?       ?
? CreatedAt               ?       ?
? CreatedBy               ?       ?
? ApprovedBy              ?       ?
? ApprovedAt              ?       ?
? ExecutedAt              ?       ?
???????????????????????????       ?
                                  ?
                                  ?
???????????????????????????       ?
?    ExecutionLogs        ?       ?
???????????????????????????       ?
? Id (PK)                 ?       ?
? ProposalId (FK) ?????????????????
? Phase                   ?
? TsqlExecuted            ?
? StartedAt               ?
? CompletedAt             ?
? DurationMs              ?
? RowsAffected            ?
? ErrorMessage            ?
? ExecutedBy              ?
???????????????????????????
            ?
            ?
            ?
???????????????????????????
?    PerformanceMetrics   ?
???????????????????????????
? Id (PK)                 ?
? ProposalId (FK)         ?
? Phase                   ?
? QueryId                 ?
? CpuTimeMs               ?
? LogicalReads            ?
? PhysicalReads           ?
? DurationMs              ?
? ExecutionCount          ?
? PlanHandle              ?
? CapturedAt              ?
???????????????????????????


???????????????????????????
?    AgentThoughts        ?
???????????????????????????
? Id (PK)                 ?
? ProposalId (FK)         ?  ? Nullable
? AgentName               ?
? ThoughtType             ?
? Content                 ?
? Metadata (JSON)         ?
? Timestamp               ?
???????????????????????????


???????????????????????????
?    AuditLog             ?
???????????????????????????
? Id (PK)                 ?
? EntityType              ?
? EntityId                ?
? Action                  ?
? PerformedBy             ?
? Timestamp               ?
? OldValue (JSON)         ?
? NewValue (JSON)         ?
? IpAddress               ?
???????????????????????????
```

---

## ?? Database Schema

### **Database: ADRAMetadata**

This database stores all ADRA operational data (proposals, logs, metrics).

### **Database: Production (User's Database)**

This is the monitored SQL Server instance. ADRA only has READ access to DMVs:
- `sys.dm_exec_query_stats`
- `sys.dm_exec_sql_text`
- `sys.dm_exec_query_plan`
- `sys.indexes`
- `sys.columns`

---

## ?? Table Definitions

### **1. PendingActions**

Stores AI-generated optimization proposals awaiting human approval.

```sql
CREATE TABLE PendingActions (
    Id INT PRIMARY KEY IDENTITY(1,1),
    TsqlCode NVARCHAR(MAX) NOT NULL,
    Reasoning NVARCHAR(MAX) NOT NULL,
    RollbackSql NVARCHAR(MAX) NOT NULL,
    RiskLevel VARCHAR(10) NOT NULL CHECK (RiskLevel IN ('LOW', 'MEDIUM', 'HIGH')),
    Status VARCHAR(20) NOT NULL DEFAULT 'pending' CHECK (Status IN ('pending', 'approved', 'rejected', 'executed', 'rolled_back')),
    TargetQuery NVARCHAR(MAX) NULL,
    ExecutionPlan XML NULL,
    EstimatedImpact NVARCHAR(500) NULL,

    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CreatedBy VARCHAR(100) NOT NULL DEFAULT 'DBAAgent',

    ApprovedBy VARCHAR(100) NULL,
    ApprovedAt DATETIME2 NULL,
    ApprovalComments NVARCHAR(1000) NULL,

    RejectedBy VARCHAR(100) NULL,
    RejectedAt DATETIME2 NULL,
    RejectionReason NVARCHAR(1000) NULL,

    ExecutedAt DATETIME2 NULL,
    ExecutionDurationMs INT NULL,

    RolledBackAt DATETIME2 NULL,
    RollbackReason NVARCHAR(1000) NULL,

    CONSTRAINT CK_ApprovedOrRejected CHECK (
        (ApprovedBy IS NULL OR RejectedBy IS NULL)
    ),

    INDEX IX_PendingActions_Status (Status, CreatedAt DESC),
    INDEX IX_PendingActions_CreatedAt (CreatedAt DESC),
    INDEX IX_PendingActions_RiskLevel (RiskLevel, Status)
);
```

**Sample Data:**
```sql
INSERT INTO PendingActions (TsqlCode, Reasoning, RollbackSql, RiskLevel, EstimatedImpact)
VALUES (
    'CREATE NONCLUSTERED INDEX IX_Orders_CustomerId ON dbo.Orders(CustomerId) INCLUDE (OrderDate, TotalAmount) WITH (ONLINE = ON)',
    'Missing index on Orders.CustomerId causing table scan (2.4M rows scanned, 10 returned)',
    'DROP INDEX IX_Orders_CustomerId ON dbo.Orders',
    'LOW',
    'Duration: 850ms ? 10ms (98.8% reduction)'
);
```

---

### **2. ExecutionLogs**

Audit trail of all TSQL executions (proposals and rollbacks).

```sql
CREATE TABLE ExecutionLogs (
    Id INT PRIMARY KEY IDENTITY(1,1),
    ProposalId INT NOT NULL,
    Phase VARCHAR(20) NOT NULL CHECK (Phase IN ('proposal', 'rollback')),
    TsqlExecuted NVARCHAR(MAX) NOT NULL,

    StartedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CompletedAt DATETIME2 NULL,
    DurationMs AS DATEDIFF(MILLISECOND, StartedAt, CompletedAt) PERSISTED,

    RowsAffected INT NULL,
    ErrorMessage NVARCHAR(MAX) NULL,
    IsSuccess BIT NOT NULL DEFAULT 1,

    ExecutedBy VARCHAR(100) NOT NULL,
    ServerName VARCHAR(100) NOT NULL,
    DatabaseName VARCHAR(100) NOT NULL,

    CONSTRAINT FK_ExecutionLogs_PendingActions FOREIGN KEY (ProposalId) 
        REFERENCES PendingActions(Id),

    INDEX IX_ExecutionLogs_ProposalId (ProposalId, StartedAt DESC),
    INDEX IX_ExecutionLogs_StartedAt (StartedAt DESC)
);
```

**Sample Data:**
```sql
INSERT INTO ExecutionLogs (ProposalId, Phase, TsqlExecuted, CompletedAt, RowsAffected, ExecutedBy, ServerName, DatabaseName)
VALUES (
    42,
    'proposal',
    'CREATE NONCLUSTERED INDEX IX_Orders_CustomerId ON dbo.Orders(CustomerId)',
    DATEADD(SECOND, 3, GETUTCDATE()),
    0,
    'GatekeeperService',
    'PROD-SQL01',
    'ECommerceDB'
);
```

---

### **3. PerformanceMetrics**

Before/after performance metrics for proposals.

```sql
CREATE TABLE PerformanceMetrics (
    Id INT PRIMARY KEY IDENTITY(1,1),
    ProposalId INT NOT NULL,
    Phase VARCHAR(20) NOT NULL CHECK (Phase IN ('baseline', 'current')),

    QueryId VARCHAR(100) NOT NULL,
    QueryText NVARCHAR(MAX) NULL,

    CpuTimeMs BIGINT NOT NULL,
    LogicalReads BIGINT NOT NULL,
    PhysicalReads BIGINT NOT NULL,
    DurationMs BIGINT NOT NULL,
    ExecutionCount INT NOT NULL,

    PlanHandle VARBINARY(64) NULL,
    QueryPlan XML NULL,

    CapturedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),

    CONSTRAINT FK_PerformanceMetrics_PendingActions FOREIGN KEY (ProposalId)
        REFERENCES PendingActions(Id),

    INDEX IX_PerformanceMetrics_ProposalId_Phase (ProposalId, Phase),
    INDEX IX_PerformanceMetrics_CapturedAt (CapturedAt DESC)
);
```

**Sample Data:**
```sql
-- Baseline metrics (before optimization)
INSERT INTO PerformanceMetrics (ProposalId, Phase, QueryId, CpuTimeMs, LogicalReads, DurationMs, ExecutionCount)
VALUES (42, 'baseline', 'query_12345', 320, 45000, 850, 1250);

-- Current metrics (after optimization)
INSERT INTO PerformanceMetrics (ProposalId, Phase, QueryId, CpuTimeMs, LogicalReads, DurationMs, ExecutionCount)
VALUES (42, 'current', 'query_12345', 5, 50, 10, 1250);
```

**Performance Calculation View:**
```sql
CREATE VIEW vw_PerformanceComparison AS
SELECT 
    p.ProposalId,
    baseline.CpuTimeMs AS BaselineCpuMs,
    current.CpuTimeMs AS CurrentCpuMs,
    CAST((baseline.CpuTimeMs - current.CpuTimeMs) * 100.0 / baseline.CpuTimeMs AS DECIMAL(5,2)) AS CpuReductionPct,

    baseline.LogicalReads AS BaselineReads,
    current.LogicalReads AS CurrentReads,
    CAST((baseline.LogicalReads - current.LogicalReads) * 100.0 / baseline.LogicalReads AS DECIMAL(5,2)) AS ReadsReductionPct,

    baseline.DurationMs AS BaselineDurationMs,
    current.DurationMs AS CurrentDurationMs,
    CAST((baseline.DurationMs - current.DurationMs) * 100.0 / baseline.DurationMs AS DECIMAL(5,2)) AS DurationReductionPct,

    CASE 
        WHEN current.DurationMs < baseline.DurationMs THEN 'Improved'
        WHEN current.DurationMs > baseline.DurationMs * 1.1 THEN 'Degraded'
        ELSE 'NoChange'
    END AS PerformanceStatus
FROM PendingActions p
INNER JOIN PerformanceMetrics baseline ON p.Id = baseline.ProposalId AND baseline.Phase = 'baseline'
INNER JOIN PerformanceMetrics current ON p.Id = current.ProposalId AND current.Phase = 'current';
```

---

### **4. AgentThoughts**

Stores agent reasoning for observability (LangSmith-style tracing).

```sql
CREATE TABLE AgentThoughts (
    Id BIGINT PRIMARY KEY IDENTITY(1,1),
    ProposalId INT NULL,
    AgentName VARCHAR(50) NOT NULL CHECK (AgentName IN ('DBA', 'Safety', 'Orchestrator')),
    ThoughtType VARCHAR(20) NOT NULL CHECK (ThoughtType IN ('observation', 'thought', 'action', 'validation')),
    Content NVARCHAR(MAX) NOT NULL,
    Metadata NVARCHAR(MAX) NULL, -- JSON
    Timestamp DATETIME2 NOT NULL DEFAULT GETUTCDATE(),

    CONSTRAINT FK_AgentThoughts_PendingActions FOREIGN KEY (ProposalId)
        REFERENCES PendingActions(Id),

    INDEX IX_AgentThoughts_ProposalId (ProposalId, Timestamp DESC),
    INDEX IX_AgentThoughts_Timestamp (Timestamp DESC)
);
```

**Sample Data:**
```sql
INSERT INTO AgentThoughts (ProposalId, AgentName, ThoughtType, Content, Metadata)
VALUES 
(42, 'DBA', 'observation', 'Found slow query: SELECT * FROM Orders WHERE CustomerId = @id', '{"queryId": "query_12345"}'),
(42, 'DBA', 'thought', 'Analyzing execution plan... Detected table scan on Orders table', '{"tableName": "Orders"}'),
(42, 'DBA', 'action', 'Proposing nonclustered index on CustomerId column', '{"indexName": "IX_Orders_CustomerId"}'),
(42, 'Safety', 'validation', 'Validated proposal. No destructive operations detected. Risk level: LOW', '{"riskLevel": "LOW"}');
```

---

### **5. AuditLog**

Immutable audit log for compliance (SOC 2, GDPR).

```sql
CREATE TABLE AuditLog (
    Id BIGINT PRIMARY KEY IDENTITY(1,1),
    EntityType VARCHAR(50) NOT NULL, -- 'PendingAction', 'ExecutionLog', etc.
    EntityId INT NOT NULL,
    Action VARCHAR(50) NOT NULL, -- 'Created', 'Approved', 'Executed', 'RolledBack'

    PerformedBy VARCHAR(100) NOT NULL,
    Timestamp DATETIME2 NOT NULL DEFAULT GETUTCDATE(),

    OldValue NVARCHAR(MAX) NULL, -- JSON snapshot
    NewValue NVARCHAR(MAX) NULL, -- JSON snapshot

    IpAddress VARCHAR(45) NULL,
    UserAgent VARCHAR(500) NULL,

    INDEX IX_AuditLog_EntityType_EntityId (EntityType, EntityId, Timestamp DESC),
    INDEX IX_AuditLog_Timestamp (Timestamp DESC),
    INDEX IX_AuditLog_PerformedBy (PerformedBy, Timestamp DESC)
);
```

**Sample Data:**
```sql
INSERT INTO AuditLog (EntityType, EntityId, Action, PerformedBy, OldValue, NewValue, IpAddress)
VALUES (
    'PendingAction',
    42,
    'Approved',
    'john.doe@company.com',
    '{"Status": "pending"}',
    '{"Status": "approved", "ApprovedBy": "john.doe@company.com", "ApprovedAt": "2024-01-15T14:30:00Z"}',
    '192.168.1.100'
);
```

---

## ?? Indexes & Performance

### **Index Strategy**

| Table | Index Name | Columns | Purpose |
|-------|-----------|---------|---------|
| `PendingActions` | `IX_PendingActions_Status` | `Status, CreatedAt DESC` | Filter pending/approved proposals |
| `PendingActions` | `IX_PendingActions_RiskLevel` | `RiskLevel, Status` | Filter by risk level |
| `ExecutionLogs` | `IX_ExecutionLogs_ProposalId` | `ProposalId, StartedAt DESC` | Get logs for proposal |
| `PerformanceMetrics` | `IX_PerformanceMetrics_ProposalId_Phase` | `ProposalId, Phase` | Baseline vs. current comparison |
| `AgentThoughts` | `IX_AgentThoughts_Timestamp` | `Timestamp DESC` | Real-time thought stream |
| `AuditLog` | `IX_AuditLog_Timestamp` | `Timestamp DESC` | Recent audit entries |

### **Partitioning Strategy (Future)**

For high-volume deployments:

```sql
-- Partition AgentThoughts by month (for retention policies)
CREATE PARTITION FUNCTION PF_Timestamp_Monthly (DATETIME2)
AS RANGE RIGHT FOR VALUES ('2024-02-01', '2024-03-01', '2024-04-01');

CREATE PARTITION SCHEME PS_Timestamp_Monthly
AS PARTITION PF_Timestamp_Monthly ALL TO ([PRIMARY]);

ALTER TABLE AgentThoughts
DROP CONSTRAINT PK_AgentThoughts;

ALTER TABLE AgentThoughts
ADD CONSTRAINT PK_AgentThoughts PRIMARY KEY (Id, Timestamp)
ON PS_Timestamp_Monthly(Timestamp);
```

---

## ?? Stored Procedures

### **1. sp_GetTopExpensiveQueries**

Retrieves top 10 expensive queries from DMVs.

```sql
CREATE PROCEDURE sp_GetTopExpensiveQueries
    @SortBy VARCHAR(20) = 'cpu', -- 'cpu', 'reads', 'duration'
    @TopN INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    WITH QueryStats AS (
        SELECT 
            CAST(qt.text AS NVARCHAR(MAX)) AS QueryText,
            qs.total_worker_time / 1000 AS TotalCpuMs,
            qs.total_logical_reads AS TotalLogicalReads,
            qs.total_elapsed_time / 1000 AS TotalDurationMs,
            qs.execution_count AS ExecutionCount,
            qs.total_worker_time / qs.execution_count / 1000 AS AvgCpuMs,
            qs.total_logical_reads / qs.execution_count AS AvgLogicalReads,
            qs.total_elapsed_time / qs.execution_count / 1000 AS AvgDurationMs,
            qp.query_plan AS ExecutionPlan,
            qs.plan_handle AS PlanHandle
        FROM sys.dm_exec_query_stats qs
        CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) qt
        CROSS APPLY sys.dm_exec_query_plan(qs.plan_handle) qp
        WHERE qt.text NOT LIKE '%sp_GetTopExpensiveQueries%' -- Exclude this proc
    )
    SELECT TOP (@TopN) *
    FROM QueryStats
    ORDER BY 
        CASE 
            WHEN @SortBy = 'cpu' THEN TotalCpuMs
            WHEN @SortBy = 'reads' THEN TotalLogicalReads
            WHEN @SortBy = 'duration' THEN TotalDurationMs
        END DESC;
END;
GO
```

---

### **2. sp_GetTableSchema**

Retrieves schema information for a table (used by Schema Plugin).

```sql
CREATE PROCEDURE sp_GetTableSchema
    @TableName NVARCHAR(256)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SchemaName NVARCHAR(128), @ObjectName NVARCHAR(128);

    SELECT 
        @SchemaName = PARSENAME(@TableName, 2),
        @ObjectName = PARSENAME(@TableName, 1);

    -- Columns
    SELECT 
        c.name AS ColumnName,
        t.name AS DataType,
        c.max_length AS MaxLength,
        c.is_nullable AS IsNullable,
        c.is_identity AS IsIdentity,
        CASE WHEN pk.column_id IS NOT NULL THEN 1 ELSE 0 END AS IsPrimaryKey
    FROM sys.columns c
    INNER JOIN sys.types t ON c.user_type_id = t.user_type_id
    LEFT JOIN (
        SELECT ic.object_id, ic.column_id
        FROM sys.index_columns ic
        INNER JOIN sys.indexes i ON ic.object_id = i.object_id AND ic.index_id = i.index_id
        WHERE i.is_primary_key = 1
    ) pk ON c.object_id = pk.object_id AND c.column_id = pk.column_id
    WHERE c.object_id = OBJECT_ID(@TableName)
    ORDER BY c.column_id;

    -- Indexes
    SELECT 
        i.name AS IndexName,
        i.type_desc AS IndexType,
        STRING_AGG(c.name, ', ') WITHIN GROUP (ORDER BY ic.key_ordinal) AS Columns,
        i.is_unique AS IsUnique
    FROM sys.indexes i
    INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
    INNER JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
    WHERE i.object_id = OBJECT_ID(@TableName)
    GROUP BY i.index_id, i.name, i.type_desc, i.is_unique
    ORDER BY i.index_id;

    -- Table size
    SELECT 
        SUM(a.total_pages) * 8 / 1024.0 AS TableSizeMB,
        SUM(p.rows) AS RowCount
    FROM sys.partitions p
    INNER JOIN sys.allocation_units a ON p.partition_id = a.container_id
    WHERE p.object_id = OBJECT_ID(@TableName) AND p.index_id IN (0, 1);
END;
GO
```

---

### **3. sp_CaptureMetrics**

Captures performance metrics for a query.

```sql
CREATE PROCEDURE sp_CaptureMetrics
    @ProposalId INT,
    @Phase VARCHAR(20), -- 'baseline' or 'current'
    @QueryText NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO PerformanceMetrics (
        ProposalId, Phase, QueryId, QueryText,
        CpuTimeMs, LogicalReads, PhysicalReads, DurationMs, ExecutionCount,
        PlanHandle, QueryPlan
    )
    SELECT 
        @ProposalId,
        @Phase,
        CONVERT(VARCHAR(100), HASHBYTES('MD5', qt.text), 2) AS QueryId,
        CAST(qt.text AS NVARCHAR(MAX)),
        qs.total_worker_time / 1000,
        qs.total_logical_reads,
        qs.total_physical_reads,
        qs.total_elapsed_time / 1000,
        qs.execution_count,
        qs.plan_handle,
        qp.query_plan
    FROM sys.dm_exec_query_stats qs
    CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) qt
    CROSS APPLY sys.dm_exec_query_plan(qs.plan_handle) qp
    WHERE qt.text LIKE '%' + @QueryText + '%'
        AND qt.text NOT LIKE '%sp_CaptureMetrics%';
END;
GO
```

---

## ?? Views

### **vw_ProposalSummary**

Dashboard view for pending proposals.

```sql
CREATE VIEW vw_ProposalSummary AS
SELECT 
    p.Id,
    p.TsqlCode,
    LEFT(p.Reasoning, 200) + '...' AS ReasoningSummary,
    p.RiskLevel,
    p.Status,
    p.EstimatedImpact,
    p.CreatedAt,
    p.ApprovedBy,
    p.ApprovedAt,
    DATEDIFF(MINUTE, p.CreatedAt, ISNULL(p.ApprovedAt, GETUTCDATE())) AS MinutesToApproval,
    (SELECT COUNT(*) FROM AgentThoughts WHERE ProposalId = p.Id) AS ThoughtCount
FROM PendingActions p;
GO
```

---

## ?? Sample Queries

### **Get Pending Proposals by Risk Level**

```sql
SELECT Id, RiskLevel, EstimatedImpact, CreatedAt
FROM PendingActions
WHERE Status = 'pending'
ORDER BY 
    CASE RiskLevel 
        WHEN 'HIGH' THEN 1 
        WHEN 'MEDIUM' THEN 2 
        WHEN 'LOW' THEN 3 
    END,
    CreatedAt DESC;
```

### **Performance Improvement Report**

```sql
SELECT 
    p.Id AS ProposalId,
    p.Status,
    comp.BaselineDurationMs,
    comp.CurrentDurationMs,
    comp.DurationReductionPct AS ImprovementPct,
    comp.PerformanceStatus
FROM PendingActions p
INNER JOIN vw_PerformanceComparison comp ON p.Id = comp.ProposalId
WHERE p.Status = 'executed'
ORDER BY comp.DurationReductionPct DESC;
```

### **Agent Thought Timeline**

```sql
SELECT 
    Timestamp,
    AgentName,
    ThoughtType,
    Content
FROM AgentThoughts
WHERE ProposalId = 42
ORDER BY Timestamp ASC;
```

### **Audit Trail for Proposal**

```sql
SELECT 
    Timestamp,
    Action,
    PerformedBy,
    NewValue
FROM AuditLog
WHERE EntityType = 'PendingAction' AND EntityId = 42
ORDER BY Timestamp ASC;
```

---

## ?? Data Retention Policies

| Table | Retention | Cleanup Strategy |
|-------|-----------|------------------|
| `PendingActions` | 6 months | Archive executed/rejected proposals |
| `ExecutionLogs` | 12 months | Partition by month |
| `PerformanceMetrics` | 3 months | Delete baseline after rollback |
| `AgentThoughts` | 1 month | Partition + archive to blob storage |
| `AuditLog` | 7 years | Immutable, compress old partitions |

---

## ?? Test Data Setup

```sql
-- Insert sample pending proposal
EXEC sp_executesql N'
INSERT INTO PendingActions (TsqlCode, Reasoning, RollbackSql, RiskLevel, EstimatedImpact)
VALUES (
    ''CREATE NONCLUSTERED INDEX IX_Orders_CustomerId ON dbo.Orders(CustomerId) WITH (ONLINE = ON)'',
    ''Missing index on Orders.CustomerId. Query scans 2.4M rows but returns 10.'',
    ''DROP INDEX IX_Orders_CustomerId ON dbo.Orders'',
    ''LOW'',
    ''Duration: 850ms ? 10ms (98.8% reduction)''
)';

-- Simulate approval
UPDATE PendingActions 
SET Status = 'approved', 
    ApprovedBy = 'john.doe@company.com', 
    ApprovedAt = GETUTCDATE()
WHERE Id = 1;

-- Insert baseline metrics
INSERT INTO PerformanceMetrics (ProposalId, Phase, QueryId, CpuTimeMs, LogicalReads, DurationMs, ExecutionCount)
VALUES (1, 'baseline', 'query_12345', 320, 45000, 850, 1250);

-- Insert current metrics (after optimization)
INSERT INTO PerformanceMetrics (ProposalId, Phase, QueryId, CpuTimeMs, LogicalReads, DurationMs, ExecutionCount)
VALUES (1, 'current', 'query_12345', 5, 50, 10, 1250);
```

---

**Document Owner**: Gaurav Pal  
**Last Reviewed**: 2024  
**Schema Version**: 1.0
