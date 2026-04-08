-- ============================================================================
-- ADRA Seed Data - Sample Proposals for Testing
-- Creates sample proposals in various states for development/testing
-- ============================================================================

USE ADRAMetadata;
GO

SET QUOTED_IDENTIFIER ON;
GO

PRINT '============================================================';
PRINT 'Seeding sample data for ADRA testing...';
PRINT '============================================================';
PRINT '';

-- Clear existing data (optional - comment out for production)
DELETE FROM AgentThoughts;
DELETE FROM PerformanceMetrics;
DELETE FROM ExecutionLogs;
DELETE FROM AuditLog;
DELETE FROM PendingActions;

DBCC CHECKIDENT ('PendingActions', RESEED, 0);
DBCC CHECKIDENT ('ExecutionLogs', RESEED, 0);
DBCC CHECKIDENT ('PerformanceMetrics', RESEED, 0);
DBCC CHECKIDENT ('AgentThoughts', RESEED, 0);
DBCC CHECKIDENT ('AuditLog', RESEED, 0);

PRINT 'Existing data cleared';
PRINT '';

-- ============================================================
-- Sample Proposal 1: Pending - Missing Index (LOW RISK)
-- ============================================================
INSERT INTO PendingActions (
    TsqlCode, 
    Reasoning, 
    RollbackSql, 
    RiskLevel, 
    Status,
    TargetQuery,
    EstimatedImpact,
    CreatedAt,
    CreatedBy
)
VALUES (
    'CREATE NONCLUSTERED INDEX IX_Orders_CustomerId ON dbo.Orders(CustomerId) INCLUDE (OrderDate, TotalAmount);',
    'Missing index on CustomerId causing table scans. 1,500 executions per hour with avg 850ms duration. Adding this index will eliminate table scans and reduce logical reads by 99%.',
    'DROP INDEX IX_Orders_CustomerId ON dbo.Orders;',
    'LOW',
    'pending',
    'SELECT OrderId, OrderDate, TotalAmount FROM Orders WHERE CustomerId = @id',
    'Duration: 850ms ? 10ms (98.8% faster), Reads: 45,000 ? 120 (99.7% reduction)',
    DATEADD(MINUTE, -30, GETUTCDATE()),
    'DBAAgent'
);

DECLARE @Proposal1Id INT = SCOPE_IDENTITY();

-- Agent thoughts for proposal 1
INSERT INTO AgentThoughts (ProposalId, AgentName, ThoughtType, Content, Timestamp)
VALUES 
    (@Proposal1Id, 'DBA', 'observation', '?? Monitoring detected expensive query on Orders table: 850ms avg duration, 1,500 executions/hour', DATEADD(MINUTE, -30, GETUTCDATE())),
    (@Proposal1Id, 'DBA', 'thought', '?? Query is filtering on CustomerId but no index exists. Table has 1M rows. Execution plan shows table scan.', DATEADD(MINUTE, -29, GETUTCDATE())),
    (@Proposal1Id, 'DBA', 'action', '?? Generated proposal: CREATE INDEX IX_Orders_CustomerId with INCLUDE columns for covering index', DATEADD(MINUTE, -28, GETUTCDATE())),
    (@Proposal1Id, 'Safety', 'validation', '? Proposal validated: LOW risk, non-blocking online index creation, rollback is simple DROP INDEX', DATEADD(MINUTE, -27, GETUTCDATE()));

PRINT 'Created Proposal 1: Pending - Missing Index on Orders.CustomerId (LOW RISK)';

-- ============================================================
-- Sample Proposal 2: Approved - Update Statistics (LOW RISK)
-- ============================================================
INSERT INTO PendingActions (
    TsqlCode, 
    Reasoning, 
    RollbackSql, 
    RiskLevel, 
    Status,
    TargetQuery,
    EstimatedImpact,
    CreatedAt,
    CreatedBy,
    ApprovedBy,
    ApprovedAt,
    ApprovalComments
)
VALUES (
    'UPDATE STATISTICS dbo.Products WITH FULLSCAN;',
    'Statistics on Products table are out of date (last updated 30 days ago). Query optimizer is generating suboptimal plans causing excessive scans.',
    '-- No rollback needed for statistics update',
    'LOW',
    'approved',
    'SELECT * FROM Products WHERE CategoryId = @id',
    'Expected: Better query plans, reduced CPU time by ~20%',
    DATEADD(HOUR, -2, GETUTCDATE()),
    'DBAAgent',
    'john.doe@company.com',
    DATEADD(HOUR, -1, GETUTCDATE()),
    'Statistics are indeed stale. Safe to proceed.'
);

DECLARE @Proposal2Id INT = SCOPE_IDENTITY();

-- Audit log for approval
INSERT INTO AuditLog (EntityType, EntityId, Action, PerformedBy, Timestamp, IpAddress)
VALUES ('PendingAction', @Proposal2Id, 'Approved', 'john.doe@company.com', DATEADD(HOUR, -1, GETUTCDATE()), '192.168.1.100');

PRINT 'Created Proposal 2: Approved - Update Statistics on Products (LOW RISK)';

-- ============================================================
-- Sample Proposal 3: Executed - Partitioning Strategy (MEDIUM RISK)
-- ============================================================
INSERT INTO PendingActions (
    TsqlCode, 
    Reasoning, 
    RollbackSql, 
    RiskLevel, 
    Status,
    TargetQuery,
    EstimatedImpact,
    CreatedAt,
    CreatedBy,
    ApprovedBy,
    ApprovedAt,
    ExecutedAt,
    ExecutionDurationMs
)
VALUES (
    'CREATE PARTITION FUNCTION PF_OrderDate (datetime2) AS RANGE RIGHT FOR VALUES (''2023-01-01'', ''2024-01-01'', ''2025-01-01'');',
    'Orders table has 10M rows spanning 5 years. Queries filter by date range. Partitioning will improve query performance and enable sliding window maintenance.',
    'DROP PARTITION FUNCTION PF_OrderDate;',
    'MEDIUM',
    'executed',
    'SELECT * FROM Orders WHERE OrderDate >= @startDate AND OrderDate < @endDate',
    'Duration: 2,500ms ? 800ms (68% faster) for date range queries',
    DATEADD(DAY, -1, GETUTCDATE()),
    'DBAAgent',
    'jane.smith@company.com',
    DATEADD(HOUR, -12, GETUTCDATE()),
    DATEADD(HOUR, -11, GETUTCDATE()),
    1523
);

DECLARE @Proposal3Id INT = SCOPE_IDENTITY();

-- Execution log
INSERT INTO ExecutionLogs (ProposalId, Phase, TsqlExecuted, StartedAt, CompletedAt, RowsAffected, IsSuccess, ExecutedBy, ServerName, DatabaseName)
VALUES (@Proposal3Id, 'proposal', 'CREATE PARTITION FUNCTION PF_OrderDate...', DATEADD(HOUR, -11, GETUTCDATE()), DATEADD(HOUR, -11, DATEADD(SECOND, 1, GETUTCDATE())), 0, 1, 'GatekeeperService', 'PROD-DB-01', 'ProductionDB');

-- Performance metrics (baseline)
INSERT INTO PerformanceMetrics (ProposalId, Phase, QueryId, QueryText, CpuTimeMs, LogicalReads, PhysicalReads, DurationMs, ExecutionCount, CapturedAt)
VALUES (@Proposal3Id, 'baseline', 'Q3A2F1E4', 'SELECT * FROM Orders WHERE OrderDate...', 125000, 5000000, 12000, 450000, 800, DATEADD(HOUR, -11, GETUTCDATE()));

-- Performance metrics (current)
INSERT INTO PerformanceMetrics (ProposalId, Phase, QueryId, QueryText, CpuTimeMs, LogicalReads, PhysicalReads, DurationMs, ExecutionCount, CapturedAt)
VALUES (@Proposal3Id, 'current', 'Q3A2F1E4', 'SELECT * FROM Orders WHERE OrderDate...', 45000, 1800000, 3000, 160000, 820, DATEADD(HOUR, -6, GETUTCDATE()));

PRINT 'Created Proposal 3: Executed - Partition Function (MEDIUM RISK)';

-- ============================================================
-- Sample Proposal 4: Rejected - Risky Change (HIGH RISK)
-- ============================================================
INSERT INTO PendingActions (
    TsqlCode, 
    Reasoning, 
    RollbackSql, 
    RiskLevel, 
    Status,
    CreatedAt,
    CreatedBy,
    RejectedBy,
    RejectedAt,
    RejectionReason
)
VALUES (
    'ALTER TABLE Orders DROP CONSTRAINT FK_Orders_Customers;',
    'Foreign key constraint causing lock waits on Orders table during high-volume inserts.',
    'ALTER TABLE Orders ADD CONSTRAINT FK_Orders_Customers FOREIGN KEY (CustomerId) REFERENCES Customers(CustomerId);',
    'HIGH',
    'rejected',
    DATEADD(DAY, -2, GETUTCDATE()),
    'DBAAgent',
    'john.doe@company.com',
    DATEADD(DAY, -2, DATEADD(HOUR, 2, GETUTCDATE())),
    'Dropping FK is too risky - referential integrity would be lost. Need to investigate application-level locking instead.'
);

DECLARE @Proposal4Id INT = SCOPE_IDENTITY();

-- Audit log for rejection
INSERT INTO AuditLog (EntityType, EntityId, Action, PerformedBy, Timestamp, NewValue, IpAddress)
VALUES ('PendingAction', @Proposal4Id, 'Rejected', 'john.doe@company.com', DATEADD(DAY, -2, DATEADD(HOUR, 2, GETUTCDATE())), 'Dropping FK is too risky', '192.168.1.100');

PRINT 'Created Proposal 4: Rejected - Drop Foreign Key (HIGH RISK)';

-- ============================================================
-- Sample Proposal 5: Rolled Back - Performance Degraded
-- ============================================================
INSERT INTO PendingActions (
    TsqlCode, 
    Reasoning, 
    RollbackSql, 
    RiskLevel, 
    Status,
    CreatedAt,
    CreatedBy,
    ApprovedBy,
    ApprovedAt,
    ExecutedAt,
    ExecutionDurationMs,
    RolledBackAt,
    RollbackReason
)
VALUES (
    'CREATE NONCLUSTERED INDEX IX_Products_Price ON dbo.Products(Price DESC);',
    'Queries filtering on price range. Adding index to improve performance.',
    'DROP INDEX IX_Products_Price ON dbo.Products;',
    'LOW',
    'rolled_back',
    DATEADD(DAY, -3, GETUTCDATE()),
    'DBAAgent',
    'jane.smith@company.com',
    DATEADD(DAY, -3, DATEADD(HOUR, 1, GETUTCDATE())),
    DATEADD(DAY, -3, DATEADD(HOUR, 2, GETUTCDATE())),
    892,
    DATEADD(DAY, -3, DATEADD(HOUR, 3, GETUTCDATE())),
    'Performance degraded: Duration increased by 15.2%, Logical reads increased by 12.5%'
);

DECLARE @Proposal5Id INT = SCOPE_IDENTITY();

-- Execution logs
INSERT INTO ExecutionLogs (ProposalId, Phase, TsqlExecuted, StartedAt, CompletedAt, RowsAffected, IsSuccess, ExecutedBy, ServerName, DatabaseName)
VALUES 
    (@Proposal5Id, 'proposal', 'CREATE NONCLUSTERED INDEX IX_Products_Price...', DATEADD(DAY, -3, DATEADD(HOUR, 2, GETUTCDATE())), DATEADD(DAY, -3, DATEADD(HOUR, 2, DATEADD(SECOND, 1, GETUTCDATE()))), 0, 1, 'GatekeeperService', 'PROD-DB-01', 'ProductionDB'),
    (@Proposal5Id, 'rollback', 'DROP INDEX IX_Products_Price ON dbo.Products;', DATEADD(DAY, -3, DATEADD(HOUR, 3, GETUTCDATE())), DATEADD(DAY, -3, DATEADD(HOUR, 3, DATEADD(SECOND, 1, GETUTCDATE()))), 0, 1, 'RollbackService', 'PROD-DB-01', 'ProductionDB');

-- Agent thoughts
INSERT INTO AgentThoughts (ProposalId, AgentName, ThoughtType, Content, Timestamp)
VALUES 
    (@Proposal5Id, 'Safety', 'validation', '?? Performance degraded: Duration increased by 15.2%', DATEADD(DAY, -3, DATEADD(HOUR, 3, GETUTCDATE()))),
    (@Proposal5Id, 'Safety', 'action', '?? Initiating rollback: Performance degradation exceeds 10% threshold', DATEADD(DAY, -3, DATEADD(HOUR, 3, GETUTCDATE()))),
    (@Proposal5Id, 'Safety', 'action', '? Rollback completed successfully', DATEADD(DAY, -3, DATEADD(HOUR, 3, GETUTCDATE())));

PRINT 'Created Proposal 5: Rolled Back - Index degraded performance';

-- ============================================================
-- Summary
-- ============================================================
PRINT '';
PRINT '============================================================';
PRINT 'Seed Data Summary:';
PRINT '';
SELECT 
    Status,
    COUNT(*) AS Count,
    STRING_AGG(CAST(Id AS VARCHAR), ', ') AS ProposalIds
FROM PendingActions
GROUP BY Status
ORDER BY Status;
PRINT '';
PRINT 'Total Proposals: 5';

DECLARE @ThoughtCount INT, @LogCount INT, @AuditCount INT, @MetricCount INT;
SELECT @ThoughtCount = COUNT(*) FROM AgentThoughts;
SELECT @LogCount = COUNT(*) FROM ExecutionLogs;
SELECT @AuditCount = COUNT(*) FROM AuditLog;
SELECT @MetricCount = COUNT(*) FROM PerformanceMetrics;

PRINT 'Total Agent Thoughts: ' + CAST(@ThoughtCount AS VARCHAR);
PRINT 'Total Execution Logs: ' + CAST(@LogCount AS VARCHAR);
PRINT 'Total Audit Logs: ' + CAST(@AuditCount AS VARCHAR);
PRINT 'Total Performance Metrics: ' + CAST(@MetricCount AS VARCHAR);
PRINT '';
PRINT 'Seed data loaded successfully!';
PRINT '============================================================';
GO
