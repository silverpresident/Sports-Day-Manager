using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SportsDay.Lib.Data;

#nullable disable

namespace SportsDay.Lib.Migrations;

/// <summary>
/// Removes the obsolete age-group column from event templates.
/// </summary>
[DbContext(typeof(SportsDayDbContext))]
[Migration("20261223000001_RemoveEventTemplateAgeGroup")]
public partial class RemoveEventTemplateAgeGroup : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AgeGroup",
            table: "EventTemplates");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AgeGroup",
            table: "EventTemplates",
            type: "nvarchar(10)",
            maxLength: 10,
            nullable: false,
            defaultValue: string.Empty);
    }
}
