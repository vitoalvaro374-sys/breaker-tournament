using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BreakerTournament.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentCheckInAndNotificationSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AutomaticCheckInTokensEnabled",
                table: "Tournaments",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "CheckInCloseMinutesAfterMatchStart",
                table: "Tournaments",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CheckInOpenMinutesBeforeMatch",
                table: "Tournaments",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CheckInReminderMinutesBeforeMatch",
                table: "Tournaments",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "DiscordNotificationsEnabled",
                table: "Tournaments",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EmailNotificationsEnabled",
                table: "Tournaments",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AutomaticCheckInTokensEnabled",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "CheckInCloseMinutesAfterMatchStart",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "CheckInOpenMinutesBeforeMatch",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "CheckInReminderMinutesBeforeMatch",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "DiscordNotificationsEnabled",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "EmailNotificationsEnabled",
                table: "Tournaments");
        }
    }
}
