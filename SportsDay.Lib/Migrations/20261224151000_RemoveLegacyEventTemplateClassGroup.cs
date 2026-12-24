using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SportsDay.Lib.Data;

#nullable disable

namespace SportsDay.Lib.Migrations;

/// <summary>
/// Removes the obsolete string class-group column from legacy event-template tables.
/// </summary>
[DbContext(typeof(SportsDayDbContext))]
[Migration("20261224151000_RemoveLegacyEventTemplateClassGroup")]
public partial class RemoveLegacyEventTemplateClassGroup : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'dbo.EventTemplates', N'ClassGroup') IS NOT NULL
            BEGIN
                DECLARE @defaultConstraintName sysname;
                DECLARE @indexName sysname;
                DECLARE @dropConstraintSql nvarchar(max);

                SELECT TOP (1) @indexName = indexDefinition.name
                FROM sys.indexes AS indexDefinition
                INNER JOIN sys.index_columns AS indexColumn
                    ON indexColumn.object_id = indexDefinition.object_id
                    AND indexColumn.index_id = indexDefinition.index_id
                INNER JOIN sys.columns AS columnDefinition
                    ON columnDefinition.object_id = indexColumn.object_id
                    AND columnDefinition.column_id = indexColumn.column_id
                WHERE indexDefinition.object_id = OBJECT_ID(N'dbo.EventTemplates')
                    AND columnDefinition.name = N'ClassGroup'
                    AND indexDefinition.is_primary_key = 0
                    AND indexDefinition.is_unique_constraint = 0;

                WHILE @indexName IS NOT NULL
                BEGIN
                    SET @dropConstraintSql = N'DROP INDEX ' + QUOTENAME(@indexName)
                        + N' ON dbo.EventTemplates;';
                    EXEC sp_executesql @dropConstraintSql;

                    SET @indexName = NULL;

                    SELECT TOP (1) @indexName = indexDefinition.name
                    FROM sys.indexes AS indexDefinition
                    INNER JOIN sys.index_columns AS indexColumn
                        ON indexColumn.object_id = indexDefinition.object_id
                        AND indexColumn.index_id = indexDefinition.index_id
                    INNER JOIN sys.columns AS columnDefinition
                        ON columnDefinition.object_id = indexColumn.object_id
                        AND columnDefinition.column_id = indexColumn.column_id
                    WHERE indexDefinition.object_id = OBJECT_ID(N'dbo.EventTemplates')
                        AND columnDefinition.name = N'ClassGroup'
                        AND indexDefinition.is_primary_key = 0
                        AND indexDefinition.is_unique_constraint = 0;
                END;

                SELECT @defaultConstraintName = defaultConstraint.name
                FROM sys.default_constraints AS defaultConstraint
                INNER JOIN sys.columns AS columnDefinition
                    ON columnDefinition.object_id = defaultConstraint.parent_object_id
                    AND columnDefinition.column_id = defaultConstraint.parent_column_id
                WHERE defaultConstraint.parent_object_id = OBJECT_ID(N'dbo.EventTemplates')
                    AND columnDefinition.name = N'ClassGroup';

                IF @defaultConstraintName IS NOT NULL
                BEGIN
                    SET @dropConstraintSql = N'ALTER TABLE dbo.EventTemplates DROP CONSTRAINT '
                        + QUOTENAME(@defaultConstraintName) + N';';
                    EXEC sp_executesql @dropConstraintSql;
                END;

                ALTER TABLE dbo.EventTemplates DROP COLUMN ClassGroup;
            END
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'dbo.EventTemplates', N'ClassGroup') IS NULL
            BEGIN
                ALTER TABLE dbo.EventTemplates
                    ADD ClassGroup nvarchar(50) NOT NULL
                    CONSTRAINT DF_EventTemplates_ClassGroup DEFAULT N'Open';
            END
            """);
    }
}
