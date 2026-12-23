using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportsDay.Lib.Migrations;

/// <summary>
/// Removes the obsolete string class-group column left by the legacy setup script.
/// </summary>
[Migration("20261223000000_RemoveLegacyParticipantEventClassGroup")]
public partial class RemoveLegacyParticipantEventClassGroup : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'dbo.Participants', N'EventClassGroup') IS NOT NULL
            BEGIN
                ALTER TABLE dbo.Participants DROP COLUMN EventClassGroup;
            END
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'dbo.Participants', N'EventClassGroup') IS NULL
            BEGIN
                ALTER TABLE dbo.Participants
                    ADD EventClassGroup nvarchar(50) NOT NULL
                    CONSTRAINT DF_Participants_EventClassGroup DEFAULT N'Open';
            END
            """);
    }
}
