using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyLeague.Infrastructure.Migrations.FootballDb
{
    /// <inheritdoc />
    public partial class AddTournamentFlexibleFormat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsResultOnly",
                schema: "football",
                table: "FootballMatches",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PlacementPosition",
                schema: "football",
                table: "FootballMatches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlayoffLabel",
                schema: "football",
                table: "FootballMatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequireLineupToStart",
                schema: "football",
                table: "FootballCompetitions",
                type: "boolean",
                nullable: true,
                // Existing tournaments keep the strict start requirements.
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequireOfficialsToStart",
                schema: "football",
                table: "FootballCompetitions",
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
                schema: "football",
                table: "FootballMatches");

            migrationBuilder.DropColumn(
                name: "PlacementPosition",
                schema: "football",
                table: "FootballMatches");

            migrationBuilder.DropColumn(
                name: "PlayoffLabel",
                schema: "football",
                table: "FootballMatches");

            migrationBuilder.DropColumn(
                name: "RequireLineupToStart",
                schema: "football",
                table: "FootballCompetitions");

            migrationBuilder.DropColumn(
                name: "RequireOfficialsToStart",
                schema: "football",
                table: "FootballCompetitions");
        }
    }
}
