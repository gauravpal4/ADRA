-- ============================================================================
-- ADRA Metadata Database - AuditLog Table
-- Immutable audit log for compliance (SOC 2, GDPR)
-- ============================================================================

USE ADRAMetadata;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AuditLog')
BEGIN
    CREATE TABLE AuditLog (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,

        -- Entity being audited
        EntityType VARCHAR(50) NOT NULL,
        EntityId INT NOT NULL,
        Action VARCHAR(50) NOT NULL,

        -- Who and when
        PerformedBy NVARCHAR(100) NOT NULL,
        Timestamp DATETIME2 NOT NULL DEFAULT GETUTCDATE(),

        -- Change tracking (JSON snapshots)
        OldValue NVARCHAR(MAX) NULL,
        NewValue NVARCHAR(MAX) NULL,

        -- Security context
        IpAddress VARCHAR(50) NULL,
        UserAgent NVARCHAR(500) NULL
    );

    PRINT 'Table AuditLog created successfully';
END
ELSE
BEGIN
    PRINT 'Table AuditLog already exists';
END
GO

-- Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AuditLog_EntityType_EntityId')
BEGIN
    CREATE INDEX IX_AuditLog_EntityType_EntityId 
    ON AuditLog(EntityType, EntityId) 
    INCLUDE (Timestamp, Action, PerformedBy);

    PRINT 'Index IX_AuditLog_EntityType_EntityId created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AuditLog_Timestamp')
BEGIN
    CREATE INDEX IX_AuditLog_Timestamp 
    ON AuditLog(Timestamp DESC);

    PRINT 'Index IX_AuditLog_Timestamp created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AuditLog_PerformedBy')
BEGIN
    CREATE INDEX IX_AuditLog_PerformedBy 
    ON AuditLog(PerformedBy) 
    INCLUDE (Timestamp, Action);

    PRINT 'Index IX_AuditLog_PerformedBy created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AuditLog_Action')
BEGIN
    CREATE INDEX IX_AuditLog_Action 
    ON AuditLog(Action) 
    INCLUDE (Timestamp, EntityType);

    PRINT 'Index IX_AuditLog_Action created';
END
GO

-- Statistics
PRINT '------------------------------------------------------------';
PRINT 'AuditLog Table Schema:';
PRINT '  - Primary Key: Id (BIGINT IDENTITY)';
PRINT '  - Indexes: 4 (EntityType/EntityId, Timestamp, PerformedBy, Action)';
PRINT '  - Immutable: No foreign keys (decoupled for long-term storage)';
PRINT '  - Stores: JSON snapshots (OldValue/NewValue)';
PRINT '  - Security: IP Address and User Agent tracking';
PRINT '  - Compliance: SOC 2, GDPR, audit trail requirements';
PRINT '------------------------------------------------------------';
GO
