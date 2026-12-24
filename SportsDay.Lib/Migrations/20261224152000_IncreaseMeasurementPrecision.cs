using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SportsDay.Lib.Data;

#nullable disable

namespace SportsDay.Lib.Migrations;

/// <summary>
/// Increases record and measurement precision to four decimal places.
/// </summary>
[DbContext(typeof(SportsDayDbContext))]
[Migration("20261224152000_IncreaseMeasurementPrecision")]
public partial class IncreaseMeasurementPrecision : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<decimal>(
            name: "SpeedOrDistance",
            table: "Results",
            type: "decimal(18,4)",
            nullable: true,
            oldClrType: typeof(decimal),
            oldType: "decimal(18,2)",
            oldNullable: true);

        migrationBuilder.AlterColumn<decimal>(
            name: "Record",
            table: "EventTemplates",
            type: "decimal(18,4)",
            nullable: true,
            oldClrType: typeof(decimal),
            oldType: "decimal(18,2)",
            oldNullable: true);

        migrationBuilder.AlterColumn<decimal>(
            name: "Record",
            table: "Events",
            type: "decimal(18,4)",
            nullable: true,
            oldClrType: typeof(decimal),
            oldType: "decimal(18,2)",
            oldNullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<decimal>(
            name: "SpeedOrDistance",
            table: "Results",
            type: "decimal(18,2)",
            nullable: true,
            oldClrType: typeof(decimal),
            oldType: "decimal(18,4)",
            oldNullable: true);

        migrationBuilder.AlterColumn<decimal>(
            name: "Record",
            table: "EventTemplates",
            type: "decimal(18,2)",
            nullable: true,
            oldClrType: typeof(decimal),
            oldType: "decimal(18,4)",
            oldNullable: true);

        migrationBuilder.AlterColumn<decimal>(
            name: "Record",
            table: "Events",
            type: "decimal(18,2)",
            nullable: true,
            oldClrType: typeof(decimal),
            oldType: "decimal(18,4)",
            oldNullable: true);
    }
}
