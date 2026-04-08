-- ============================================================================
-- ADRA Metadata Database - PerformanceMetrics Table
-- Before/after performance metrics for proposals
-- ============================================================================

USE ADRAMetadata;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'PerformanceMetrics')
BEGIN
    CREATE TABLE PerformanceMetrics (
        Id INT IDENTITY(1,1) PRIMARY KEY,

        -- Relationship to proposal
        ProposalId INT NOT NULL,
        Phase VARCHAR(20) NOT NULL CHECK (Phase IN ('baseline', 'current')),

        -- Query identification
        QueryId VARCHAR(100) NOT NULL,
        QueryText NVARCHAR(MAX) NULL,

        -- Performance metrics
        CpuTimeMs BIGINT NOT NULL,
        LogicalReads BIGINT NOT NULL,
        PhysicalReads BIGINT NOT NULL,
        DurationMs BIGINT NOT NULL,
        ExecutionCount INT NOT NULL,

        -- Query plan
        PlanHandle VARBINARY(64) NULL,
        QueryPlan XML NULL,

        CapturedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),

        -- Foreign key
        CONSTRAINT FK_PerformanceMetrics_PendingActions 
            FOREIGN KEY (ProposalId) REFERENCES PendingActions(Id)
    );

    PRINT 'Table PerformanceMetrics created successfully';
END
ELSE
BEGIN
    PRINT 'Table PerformanceMetrics already exists';
END
GO

-- Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PerformanceMetrics_ProposalId_Phase')
BEGIN
    CREATE INDEX IX_PerformanceMetrics_ProposalId_Phase 
    ON PerformanceMetrics(ProposalId, Phase) 
    INCLUDE (CapturedAt, CpuTimeMs, LogicalReads, DurationMs);

    PRINT 'Index IX_PerformanceMetrics_ProposalId_Phase created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PerformanceMetrics_CapturedAt')
BEGIN
    CREATE INDEX IX_PerformanceMetrics_CapturedAt 
    ON PerformanceMetrics(CapturedAt DESC);

    PRINT 'Index IX_PerformanceMetrics_CapturedAt created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PerformanceMetrics_QueryId')
BEGIN
    CREATE INDEX IX_PerformanceMetrics_QueryId 
    ON PerformanceMetrics(QueryId) 
    INCLUDE (Phase, CapturedAt);

    PRINT 'Index IX_PerformanceMetrics_QueryId created';
END
GO

-- Statistics
PRINT '------------------------------------------------------------';
PRINT 'PerformanceMetrics Table Schema:';
PRINT '  - Primary Key: Id (IDENTITY)';
PRINT '  - Foreign Key: ProposalId ? PendingActions(Id)';
PRINT '  - Indexes: 3 (ProposalId/Phase, CapturedAt, QueryId)';
PRINT '  - Check Constraints: 1 (Phase)';
PRINT '  - Stores: CPU time, Logical/Physical reads, Duration';
PRINT '  - Optional: Query plans (XML), Plan handles';
PRINT '------------------------------------------------------------';
GO
