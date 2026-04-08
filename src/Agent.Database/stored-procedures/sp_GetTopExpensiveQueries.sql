-- ============================================================================
-- Stored Procedure: sp_GetTopExpensiveQueries
-- Queries DMVs to get the most expensive queries on the production database
-- ============================================================================

USE master; -- Run against production database
GO

IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'sp_GetTopExpensiveQueries')
BEGIN
    DROP PROCEDURE sp_GetTopExpensiveQueries;
    PRINT 'Dropped existing sp_GetTopExpensiveQueries';
END
GO

CREATE PROCEDURE sp_GetTopExpensiveQueries
    @SortBy VARCHAR(20) = 'cpu',          -- 'cpu', 'reads', or 'duration'
    @TopN INT = 10                        -- Number of queries to return
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @OrderByClause NVARCHAR(100);

    -- Determine sort order
    SET @OrderByClause = CASE LOWER(@SortBy)
        WHEN 'reads' THEN 'qs.total_logical_reads DESC'
        WHEN 'duration' THEN 'qs.total_elapsed_time DESC'
        ELSE 'qs.total_worker_time DESC' -- Default to CPU
    END;

    DECLARE @SQL NVARCHAR(MAX) = N'
    SELECT TOP (@TopN)
        CONVERT(VARCHAR(100), HASHBYTES(''MD5'', qt.text), 2) AS QueryId,
        CAST(qt.text AS NVARCHAR(MAX)) AS QueryText,
        qs.total_worker_time / 1000 AS TotalCpuTimeMs,
        qs.total_logical_reads AS TotalLogicalReads,
        qs.total_physical_reads AS TotalPhysicalReads,
        qs.total_elapsed_time / 1000 AS TotalDurationMs,
        qs.execution_count AS ExecutionCount,
        qs.total_worker_time / qs.execution_count / 1000 AS AvgCpuTimeMs,
        qs.total_logical_reads / qs.execution_count AS AvgLogicalReads,
        qs.total_elapsed_time / qs.execution_count / 1000 AS AvgDurationMs,
        CAST(qp.query_plan AS NVARCHAR(MAX)) AS ExecutionPlan,
        qs.plan_handle AS PlanHandle,
        qs.last_execution_time AS LastExecuted
    FROM sys.dm_exec_query_stats qs
    CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) qt
    CROSS APPLY sys.dm_exec_query_plan(qs.plan_handle) qp
    WHERE qt.text NOT LIKE ''%sys.dm_exec_query_stats%''
      AND qt.text NOT LIKE ''%sp_GetTopExpensiveQueries%''
    ORDER BY ' + @OrderByClause;

    EXEC sp_executesql @SQL, N'@TopN INT', @TopN;
END
GO

PRINT '------------------------------------------------------------';
PRINT 'Stored Procedure: sp_GetTopExpensiveQueries';
PRINT '  Parameters:';
PRINT '    @SortBy VARCHAR(20) = ''cpu''  -- cpu, reads, or duration';
PRINT '    @TopN INT = 10                 -- Number of results';
PRINT '  Returns: Top N expensive queries from DMVs';
PRINT '  Usage: EXEC sp_GetTopExpensiveQueries @SortBy = ''cpu'', @TopN = 5';
PRINT '------------------------------------------------------------';
GO
