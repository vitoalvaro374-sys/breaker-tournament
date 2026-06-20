using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BreakerTournament.Migrations
{
    /// <inheritdoc />
    public partial class AddRiotPlayerData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FlexQueueLP",
                table: "Players",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FlexQueueLosses",
                table: "Players",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FlexQueueRank",
                table: "Players",
                type: "TEXT",
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FlexQueueTier",
                table: "Players",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FlexQueueWins",
                table: "Players",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProfileIconId",
                table: "Players",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RiotDataLastUpdated",
                table: "Players",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RiotPuuid",
                table: "Players",
                type: "TEXT",
                maxLength: 78,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RiotSummonerId",
                table: "Players",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SoloQueueLP",
                table: "Players",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SoloQueueLosses",
                table: "Players",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SoloQueueRank",
                table: "Players",
                type: "TEXT",
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SoloQueueTier",
                table: "Players",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SoloQueueWins",
                table: "Players",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SummonerLevel",
                table: "Players",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FlexQueueLP",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "FlexQueueLosses",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "FlexQueueRank",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "FlexQueueTier",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "FlexQueueWins",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "ProfileIconId",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "RiotDataLastUpdated",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "RiotPuuid",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "RiotSummonerId",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "SoloQueueLP",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "SoloQueueLosses",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "SoloQueueRank",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "SoloQueueTier",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "SoloQueueWins",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "SummonerLevel",
                table: "Players");
        }
    }
}
