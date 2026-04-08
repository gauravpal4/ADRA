-- ============================================================================
-- ADRA Database Initialization Script
-- Creates the ADRAMetadata database and all tables
-- Run this script first to set up the ADRA infrastructure
-- ============================================================================

-- Check if database exists
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'ADRAMetadata')
BEGIN
    CREATE DATABASE ADRAMetadata;
    PRINT 'Database ADRAMetadata created successfully';
END
ELSE
BEGIN
    PRINT 'Database ADRAMetadata already exists';
END
GO

USE ADRAMetadata;
GO

PRINT '';
PRINT '============================================================';
PRINT 'ADRA Metadata Database Initialization';
PRINT 'Version: 1.0.0';
PRINT 'Date: ' + CONVERT(VARCHAR, GETDATE(), 120);
PRINT '============================================================';
PRINT '';

-- Execute all schema scripts in order
PRINT 'Creating tables...';
PRINT '';

-- 1. PendingActions (must be first due to foreign keys)
:r 001_PendingActions.sql

-- 2. ExecutionLogs
:r 002_ExecutionLogs.sql

-- 3. PerformanceMetrics
:r 003_PerformanceMetrics.sql

-- 4. AgentThoughts
:r 004_AgentThoughts.sql

-- 5. AuditLog
:r 005_AuditLog.sql

PRINT '';
PRINT '============================================================';
PRINT 'Database Initialization Complete!';
PRINT '';
PRINT 'Tables Created:';
PRINT '  1. PendingActions       - AI-generated proposals';
PRINT '  2. ExecutionLogs        - TSQL execution audit trail';
PRINT '  3. PerformanceMetrics   - Before/after performance data';
PRINT '  4. AgentThoughts        - Agent reasoning traces';
PRINT '  5. AuditLog             - Compliance audit log';
PRINT '';
PRINT 'Total Indexes: 17';
PRINT 'Total Foreign Keys: 3';
PRINT 'Total Check Constraints: 6';
PRINT '';
PRINT 'Next Steps:';
PRINT '  1. Update connection strings in appsettings.json';
PRINT '  2. Run stored procedure scripts in stored-procedures/';
PRINT '  3. Optionally load seed data from seed-data/';
PRINT '  4. Start the ADRA backend: dotnet run';
PRINT '============================================================';
PRINT '';
GO
