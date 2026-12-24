using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportsDay.Lib.Migrations
{
    /// <inheritdoc />
    public partial class SynchronizeSportsDayDbContextModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Results_EventId",
                table: "Results");

            migrationBuilder.DropIndex(
                name: "IX_Participants_TournamentId",
                table: "Participants");

            migrationBuilder.DropIndex(
                name: "IX_Events_TournamentId",
                table: "Events");

            migrationBuilder.CreateIndex(
                name: "IX_Results_EventId_ParticipantId",
                table: "Results",
                columns: new[] { "EventId", "ParticipantId" });

            migrationBuilder.CreateIndex(
                name: "IX_Participants_TournamentId_HouseId",
                table: "Participants",
                columns: new[] { "TournamentId", "HouseId" });

            migrationBuilder.CreateIndex(
                name: "IX_Events_TournamentId_EventNumber",
                table: "Events",
                columns: new[] { "TournamentId", "EventNumber" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Results_EventId_ParticipantId",
                table: "Results");

            migrationBuilder.DropIndex(
                name: "IX_Participants_TournamentId_HouseId",
                table: "Participants");

            migrationBuilder.DropIndex(
                name: "IX_Events_TournamentId_EventNumber",
                table: "Events");

            migrationBuilder.CreateIndex(
                name: "IX_Results_EventId",
                table: "Results",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_Participants_TournamentId",
                table: "Participants",
                column: "TournamentId");

            migrationBuilder.CreateIndex(
                name: "IX_Events_TournamentId",
                table: "Events",
                column: "TournamentId");
        }
    }
}
