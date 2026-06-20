using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BreakerTournament.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchTournamentPhaseRelation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TournamentPhaseId",
                table: "Matches",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Matches_TournamentPhaseId",
                table: "Matches",
                column: "TournamentPhaseId");

            migrationBuilder.AddForeignKey(
                name: "FK_Matches_TournamentPhases_TournamentPhaseId",
                table: "Matches",
                column: "TournamentPhaseId",
                principalTable: "TournamentPhases",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Matches_TournamentPhases_TournamentPhaseId",
                table: "Matches");

            migrationBuilder.DropIndex(
                name: "IX_Matches_TournamentPhaseId",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "TournamentPhaseId",
                table: "Matches");
        }
    }
}
