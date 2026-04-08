-- ============================================================================
-- ADRA Metadata Database - PendingActions Table
-- AI-generated optimization proposals awaiting human approval
-- ============================================================================

USE ADRAMetadata;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'PendingActions')
BEGIN
    CREATE TABLE PendingActions (
        Id INT IDENTITY(1,1) PRIMARY KEY,

        -- Proposal details
        TsqlCode NVARCHAR(MAX) NOT NULL,
        Reasoning NVARCHAR(MAX) NOT NULL,
        RollbackSql NVARCHAR(MAX) NOT NULL,
        RiskLevel VARCHAR(10) NOT NULL CHECK (RiskLevel IN ('LOW', 'MEDIUM', 'HIGH')),
        Status VARCHAR(20) NOT NULL DEFAULT 'pending' CHECK (Status IN ('pending', 'approved', 'rejected', 'executed', 'rolled_back')),

        -- Optional metadata
        TargetQuery NVARCHAR(MAX) NULL,
        ExecutionPlan XML NULL,
        EstimatedImpact NVARCHAR(500) NULL,

        -- Creation tracking
        CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        CreatedBy NVARCHAR(100) NOT NULL DEFAULT 'DBAAgent',

        -- Approval tracking
        ApprovedBy NVARCHAR(100) NULL,
        ApprovedAt DATETIME2 NULL,
        ApprovalComments NVARCHAR(MAX) NULL,

        -- Rejection tracking
        RejectedBy NVARCHAR(100) NULL,
        RejectedAt DATETIME2 NULL,
        RejectionReason NVARCHAR(MAX) NULL,

        -- Execution tracking
        ExecutedAt DATETIME2 NULL,
        ExecutionDurationMs INT NULL,

        -- Rollback tracking
        RolledBackAt DATETIME2 NULL,
        RollbackReason NVARCHAR(MAX) NULL
    );

    PRINT 'Table PendingActions created successfully';
END
ELSE
BEGIN
    PRINT 'Table PendingActions already exists';
END
GO

-- Indexes for performance
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PendingActions_Status')
BEGIN
    CREATE INDEX IX_PendingActions_Status 
    ON PendingActions(Status) 
    INCLUDE (CreatedAt, RiskLevel);

    PRINT 'Index IX_PendingActions_Status created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PendingActions_CreatedAt')
BEGIN
    CREATE INDEX IX_PendingActions_CreatedAt 
    ON PendingActions(CreatedAt DESC);

    PRINT 'Index IX_PendingActions_CreatedAt created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PendingActions_RiskLevel')
BEGIN
    CREATE INDEX IX_PendingActions_RiskLevel 
    ON PendingActions(RiskLevel) 
    INCLUDE (Status, CreatedAt);

    PRINT 'Index IX_PendingActions_RiskLevel created';
END
GO

-- Statistics
PRINT '------------------------------------------------------------';
PRINT 'PendingActions Table Schema:';
PRINT '  - Primary Key: Id (IDENTITY)';
PRINT '  - Indexes: 3 (Status, CreatedAt, RiskLevel)';
PRINT '  - Check Constraints: 2 (RiskLevel, Status)';
PRINT '  - Default Constraints: 2 (Status=pending, CreatedBy=DBAAgent)';
PRINT '------------------------------------------------------------';
GO
