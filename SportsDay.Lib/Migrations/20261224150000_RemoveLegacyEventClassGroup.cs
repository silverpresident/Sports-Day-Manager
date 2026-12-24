using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SportsDay.Lib.Data;

#nullable disable

namespace SportsDay.Lib.Migrations;

/// <summary>
/// Removes the obsolete string class-group column left by the legacy setup script.
/// </summary>
[DbContext(typeof(SportsDayDbContext))]
[Migration("20261224150000_RemoveLegacyEventClassGroup")]
public partial class RemoveLegacyEventClassGroup : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'dbo.Events', N'ClassGroup') IS NOT NULL
            BEGIN
                DECLARE @defaultConstraintName sysname;
                DECLARE @dropConstraintSql nvarchar(max);

                SELECT @defaultConstraintName = defaultConstraint.name
                FROM sys.default_constraints AS defaultConstraint
                INNER JOIN sys.columns AS columnDefinition
                    ON columnDefinition.object_id = defaultConstraint.parent_object_id
                    AND columnDefinition.column_id = defaultConstraint.parent_column_id
                WHERE defaultConstraint.parent_object_id = OBJECT_ID(N'dbo.Events')
                    AND columnDefinition.name = N'ClassGroup';

                IF @defaultConstraintName IS NOT NULL
                BEGIN
                    SET @dropConstraintSql = N'ALTER TABLE dbo.Events DROP CONSTRAINT '
                        + QUOTENAME(@defaultConstraintName) + N';';
                    EXEC sp_executesql @dropConstraintSql;
                END;

                ALTER TABLE dbo.Events DROP COLUMN ClassGroup;
            END
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'dbo.Events', N'ClassGroup') IS NULL
            BEGIN
                ALTER TABLE dbo.Events
                    ADD ClassGroup nvarchar(50) NOT NULL
                    CONSTRAINT DF_Events_ClassGroup DEFAULT N'Open';
            END
            """);
    }
}
