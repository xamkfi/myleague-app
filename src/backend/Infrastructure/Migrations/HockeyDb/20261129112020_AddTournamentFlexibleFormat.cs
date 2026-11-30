using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyLeague.Infrastructure.Migrations.HockeyDb
{
    /// <inheritdoc />
    public partial class AddTournamentFlexibleFormat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsResultOnly",
                schema: "hockey",
                table: "HockeyMatches",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PlacementPosition",
                schema: "hockey",
                table: "HockeyMatches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlayoffLabel",
                schema: "hockey",
                table: "HockeyMatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequireLineupToStart",
                schema: "hockey",
                table: "HockeyCompetitions",
                type: "boolean",
                nullable: true,
                // Existing tournaments keep the strict start requirements.
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequireOfficialsToStart",
                schema: "hockey",
                table: "HockeyCompetitions",
                type: "boolean",
                nullable: true,
                // Existing tournaments keep the strict start requirements.
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsResultOnly",
                schema: "hockey",
                table: "HockeyMatches");

            migrationBuilder.DropColumn(
                name: "PlacementPosition",
                schema: "hockey",
                table: "HockeyMatches");

            migrationBuilder.DropColumn(
                name: "PlayoffLabel",
                schema: "hockey",
                table: "HockeyMatches");

            migrationBuilder.DropColumn(
                name: "RequireLineupToStart",
                schema: "hockey",
                table: "HockeyCompetitions");

            migrationBuilder.DropColumn(
                name: "RequireOfficialsToStart",
                schema: "hockey",
                table: "HockeyCompetitions");
        }
    }
}
