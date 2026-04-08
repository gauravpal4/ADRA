-- ============================================================================
-- ADRA Metadata Database - AgentThoughts Table
-- Stores agent reasoning for observability (LangSmith-style tracing)
-- ============================================================================

USE ADRAMetadata;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AgentThoughts')
BEGIN
    CREATE TABLE AgentThoughts (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,

        -- Optional relationship to proposal (not all thoughts are tied to proposals)
        ProposalId INT NULL,

        -- Agent identification
        AgentName VARCHAR(50) NOT NULL CHECK (AgentName IN ('DBA', 'Safety', 'Orchestrator')),
        ThoughtType VARCHAR(20) NOT NULL CHECK (ThoughtType IN ('observation', 'thought', 'action', 'validation')),

        -- Thought content
        Content NVARCHAR(MAX) NOT NULL,
        Metadata NVARCHAR(MAX) NULL, -- JSON string for additional context

        Timestamp DATETIME2 NOT NULL DEFAULT GETUTCDATE(),

        -- Foreign key (nullable)
        CONSTRAINT FK_AgentThoughts_PendingActions 
            FOREIGN KEY (ProposalId) REFERENCES PendingActions(Id)
    );

    PRINT 'Table AgentThoughts created successfully';
END
ELSE
BEGIN
    PRINT 'Table AgentThoughts already exists';
END
GO

-- Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AgentThoughts_ProposalId')
BEGIN
    CREATE INDEX IX_AgentThoughts_ProposalId 
    ON AgentThoughts(ProposalId) 
    INCLUDE (Timestamp, AgentName, ThoughtType)
    WHERE ProposalId IS NOT NULL;

    PRINT 'Index IX_AgentThoughts_ProposalId created (filtered)';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AgentThoughts_Timestamp')
BEGIN
    CREATE INDEX IX_AgentThoughts_Timestamp 
    ON AgentThoughts(Timestamp DESC);

    PRINT 'Index IX_AgentThoughts_Timestamp created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AgentThoughts_AgentName')
BEGIN
    CREATE INDEX IX_AgentThoughts_AgentName 
    ON AgentThoughts(AgentName) 
    INCLUDE (Timestamp, ThoughtType);

    PRINT 'Index IX_AgentThoughts_AgentName created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AgentThoughts_ThoughtType')
BEGIN
    CREATE INDEX IX_AgentThoughts_ThoughtType 
    ON AgentThoughts(ThoughtType) 
    INCLUDE (Timestamp, AgentName);

    PRINT 'Index IX_AgentThoughts_ThoughtType created';
END
GO

-- Statistics
PRINT '------------------------------------------------------------';
PRINT 'AgentThoughts Table Schema:';
PRINT '  - Primary Key: Id (BIGINT IDENTITY)';
PRINT '  - Foreign Key: ProposalId ? PendingActions(Id) (NULLABLE)';
PRINT '  - Indexes: 4 (ProposalId, Timestamp, AgentName, ThoughtType)';
PRINT '  - Check Constraints: 2 (AgentName, ThoughtType)';
PRINT '  - Use Case: LangSmith-style agent tracing and observability';
PRINT '------------------------------------------------------------';
GO
