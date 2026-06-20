using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BreakerTournament.Migrations
{
    /// <inheritdoc />
    public partial class UpdateAuditLogAddUserRoleAndHashIp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "IpAddress",
                table: "AuditLogs",
                newName: "UserRole");

            migrationBuilder.AddColumn<string>(
                name: "IpAddressHash",
                table: "AuditLogs",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IpAddressHash",
                table: "AuditLogs");

            migrationBuilder.RenameColumn(
                name: "UserRole",
                table: "AuditLogs",
                newName: "IpAddress");
        }
    }
}
