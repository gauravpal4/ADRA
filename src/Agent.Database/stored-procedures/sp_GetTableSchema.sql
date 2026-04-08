-- ============================================================================
-- Stored Procedure: sp_GetTableSchema
-- Gets detailed schema information for a table (columns, indexes, size)
-- ============================================================================

USE master; -- Run against production database
GO

IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'sp_GetTableSchema')
BEGIN
    DROP PROCEDURE sp_GetTableSchema;
    PRINT 'Dropped existing sp_GetTableSchema';
END
GO

CREATE PROCEDURE sp_GetTableSchema
    @TableName NVARCHAR(256)              -- Table name (with or without schema)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SchemaName NVARCHAR(128);
    DECLARE @ObjectName NVARCHAR(128);
    DECLARE @FullTableName NVARCHAR(256);

    -- Parse schema and table name
    IF CHARINDEX('.', @TableName) > 0
    BEGIN
        SET @SchemaName = PARSENAME(@TableName, 2);
        SET @ObjectName = PARSENAME(@TableName, 1);
    END
    ELSE
    BEGIN
        SET @SchemaName = 'dbo';
        SET @ObjectName = @TableName;
    END

    SET @FullTableName = QUOTENAME(@SchemaName) + '.' + QUOTENAME(@ObjectName);

    -- Check if table exists
    IF OBJECT_ID(@FullTableName) IS NULL
    BEGIN
        RAISERROR('Table %s not found', 16, 1, @FullTableName);
        RETURN;
    END

    -- Get columns
    SELECT 
        c.name AS ColumnName,
        t.name AS DataType,
        c.max_length AS MaxLength,
        c.is_nullable AS IsNullable,
        c.is_identity AS IsIdentity,
        CASE WHEN pk.column_id IS NOT NULL THEN 1 ELSE 0 END AS IsPrimaryKey,
        c.column_id AS OrdinalPosition
    FROM sys.columns c
    INNER JOIN sys.types t ON c.user_type_id = t.user_type_id
    LEFT JOIN (
        SELECT ic.object_id, ic.column_id
        FROM sys.index_columns ic
        INNER JOIN sys.indexes i ON ic.object_id = i.object_id AND ic.index_id = i.index_id
        WHERE i.is_primary_key = 1
    ) pk ON c.object_id = pk.object_id AND c.column_id = pk.column_id
    WHERE c.object_id = OBJECT_ID(@FullTableName)
    ORDER BY c.column_id;

    -- Get indexes
    SELECT 
        i.name AS IndexName,
        i.type_desc AS IndexType,
        STRING_AGG(c.name, ', ') WITHIN GROUP (ORDER BY ic.key_ordinal) AS Columns,
        i.is_unique AS IsUnique
    FROM sys.indexes i
    INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
    INNER JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
    WHERE i.object_id = OBJECT_ID(@FullTableName)
    GROUP BY i.index_id, i.name, i.type_desc, i.is_unique
    ORDER BY i.index_id;

    -- Get table size
    SELECT 
        SUM(a.total_pages) * 8 / 1024.0 AS DataSizeMB,
        SUM(p.rows) AS [RowCount]
    FROM sys.partitions p
    INNER JOIN sys.allocation_units a ON p.partition_id = a.container_id
    WHERE p.object_id = OBJECT_ID(@FullTableName) 
      AND p.index_id IN (0, 1);
END
GO

PRINT '------------------------------------------------------------';
PRINT 'Stored Procedure: sp_GetTableSchema';
PRINT '  Parameters:';
PRINT '    @TableName NVARCHAR(256)      -- Table name (e.g., dbo.Orders)';
PRINT '  Returns: 3 result sets';
PRINT '    1. Columns (name, type, nullable, PK)';
PRINT '    2. Indexes (name, type, columns)';
PRINT '    3. Size (data size MB, row count)';
PRINT '  Usage: EXEC sp_GetTableSchema ''dbo.Orders''';
PRINT '------------------------------------------------------------';
GO
