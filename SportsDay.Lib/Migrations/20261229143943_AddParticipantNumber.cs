using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportsDay.Lib.Migrations
{
    /// <inheritdoc />
    public partial class AddParticipantNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ParticipantNumber",
                table: "Participants",
                type: "int",
                nullable: true);

            migrationBuilder.Sql("""
                ;WITH NumberedParticipants AS
                (
                    SELECT Id,
                           ROW_NUMBER() OVER (PARTITION BY TournamentId ORDER BY CreatedAt, Id) AS NextParticipantNumber
                    FROM Participants
                )
                UPDATE Participants
                SET ParticipantNumber = NumberedParticipants.NextParticipantNumber
                FROM Participants
                INNER JOIN NumberedParticipants ON NumberedParticipants.Id = Participants.Id;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "ParticipantNumber",
                table: "Participants",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Participants_TournamentId_ParticipantNumber",
                table: "Participants",
                columns: new[] { "TournamentId", "ParticipantNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Participants_TournamentId_ParticipantNumber",
                table: "Participants");

            migrationBuilder.DropColumn(
                name: "ParticipantNumber",
                table: "Participants");
        }
    }
}
