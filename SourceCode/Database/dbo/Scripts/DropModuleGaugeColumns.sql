-- Release 1.20.1: drops Module.HasNormalGauge and Module.HasNarrowGauge. Since release 1.20.0 the gauges are read from the module
-- drawing's end profiles, and the app no longer reads or writes the columns. Run once in SQL Server Management Studio after 1.20.1
-- is deployed, if publishing the SQL project doesn't drop them (it refuses to drop columns with data). The default constraints have
-- generated names, so they are looked up first.

DECLARE @Column sysname;
DECLARE @Constraint sysname;
DECLARE @Sql nvarchar(max);

DECLARE GaugeColumns CURSOR LOCAL FAST_FORWARD FOR
    SELECT c.name FROM sys.columns c
    WHERE c.object_id = OBJECT_ID(N'dbo.Module') AND c.name IN (N'HasNormalGauge', N'HasNarrowGauge');
OPEN GaugeColumns;
FETCH NEXT FROM GaugeColumns INTO @Column;
WHILE @@FETCH_STATUS = 0
BEGIN
    SELECT @Constraint = dc.name FROM sys.default_constraints dc
    JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Module') AND c.name = @Column;
    IF @Constraint IS NOT NULL
    BEGIN
        SET @Sql = N'ALTER TABLE [dbo].[Module] DROP CONSTRAINT ' + QUOTENAME(@Constraint) + N';';
        EXEC sys.sp_executesql @Sql;
    END;
    SET @Sql = N'ALTER TABLE [dbo].[Module] DROP COLUMN ' + QUOTENAME(@Column) + N';';
    EXEC sys.sp_executesql @Sql;
    SET @Constraint = NULL;
    FETCH NEXT FROM GaugeColumns INTO @Column;
END;
CLOSE GaugeColumns;
DEALLOCATE GaugeColumns;
