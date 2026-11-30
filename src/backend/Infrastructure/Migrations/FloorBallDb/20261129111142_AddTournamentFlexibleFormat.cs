using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyLeague.Infrastructure.Migrations.FloorBallDb
{
    /// <inheritdoc />
    public partial class AddTournamentFlexibleFormat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsResultOnly",
                schema: "floorball",
                table: "FloorballMatches",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PlacementPosition",
                schema: "floorball",
                table: "FloorballMatches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlayoffLabel",
                schema: "floorball",
                table: "FloorballMatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequireLineupToStart",
                schema: "floorball",
                table: "FloorballCompetitions",
                type: "boolean",
                nullable: true,
                // Existing tournaments keep the strict start requirements.
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequireOfficialsToStart",
                schema: "floorball",
                table: "FloorballCompetitions",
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
                schema: "floorball",
                table: "FloorballMatches");

            migrationBuilder.DropColumn(
                name: "PlacementPosition",
                schema: "floorball",
                table: "FloorballMatches");

            migrationBuilder.DropColumn(
                name: "PlayoffLabel",
                schema: "floorball",
                table: "FloorballMatches");

            migrationBuilder.DropColumn(
                name: "RequireLineupToStart",
                schema: "floorball",
                table: "FloorballCompetitions");

            migrationBuilder.DropColumn(
                name: "RequireOfficialsToStart",
                schema: "floorball",
                table: "FloorballCompetitions");
        }
    }
}
