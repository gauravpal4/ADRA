-- ============================================================================
-- ADRA Metadata Database - ExecutionLogs Table
-- Audit trail of all TSQL executions (proposals and rollbacks)
-- ============================================================================

USE ADRAMetadata;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ExecutionLogs')
BEGIN
    CREATE TABLE ExecutionLogs (
        Id INT IDENTITY(1,1) PRIMARY KEY,

        -- Relationship to proposal
        ProposalId INT NOT NULL,
        Phase VARCHAR(20) NOT NULL CHECK (Phase IN ('proposal', 'rollback')),
        TsqlExecuted NVARCHAR(MAX) NOT NULL,

        -- Timing
        StartedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        CompletedAt DATETIME2 NULL,
        DurationMs AS DATEDIFF(MILLISECOND, StartedAt, CompletedAt) PERSISTED,

        -- Results
        RowsAffected INT NULL,
        ErrorMessage NVARCHAR(MAX) NULL,
        IsSuccess BIT NOT NULL DEFAULT 1,

        -- Context
        ExecutedBy NVARCHAR(100) NOT NULL,
        ServerName NVARCHAR(100) NOT NULL,
        DatabaseName NVARCHAR(100) NOT NULL,

        -- Foreign key (optional - can be added after PendingActions is created)
        CONSTRAINT FK_ExecutionLogs_PendingActions 
            FOREIGN KEY (ProposalId) REFERENCES PendingActions(Id)
    );

    PRINT 'Table ExecutionLogs created successfully';
END
ELSE
BEGIN
    PRINT 'Table ExecutionLogs already exists';
END
GO

-- Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ExecutionLogs_ProposalId')
BEGIN
    CREATE INDEX IX_ExecutionLogs_ProposalId 
    ON ExecutionLogs(ProposalId) 
    INCLUDE (StartedAt, Phase, IsSuccess);

    PRINT 'Index IX_ExecutionLogs_ProposalId created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ExecutionLogs_StartedAt')
BEGIN
    CREATE INDEX IX_ExecutionLogs_StartedAt 
    ON ExecutionLogs(StartedAt DESC);

    PRINT 'Index IX_ExecutionLogs_StartedAt created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ExecutionLogs_Phase_IsSuccess')
BEGIN
    CREATE INDEX IX_ExecutionLogs_Phase_IsSuccess 
    ON ExecutionLogs(Phase, IsSuccess) 
    INCLUDE (StartedAt, ProposalId);

    PRINT 'Index IX_ExecutionLogs_Phase_IsSuccess created';
END
GO

-- Statistics
PRINT '------------------------------------------------------------';
PRINT 'ExecutionLogs Table Schema:';
PRINT '  - Primary Key: Id (IDENTITY)';
PRINT '  - Foreign Key: ProposalId ? PendingActions(Id)';
PRINT '  - Indexes: 3 (ProposalId, StartedAt, Phase/IsSuccess)';
PRINT '  - Computed Column: DurationMs (PERSISTED)';
PRINT '  - Check Constraints: 1 (Phase)';
PRINT '------------------------------------------------------------';
GO
