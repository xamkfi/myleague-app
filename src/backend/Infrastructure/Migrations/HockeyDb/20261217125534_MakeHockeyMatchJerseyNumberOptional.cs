using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyLeague.Infrastructure.Migrations.HockeyDb
{
    /// <inheritdoc />
    /// <remarks>
    /// EF Core also scaffolds a drop of a CoachChallengeRules key column on HockeyCompetitionDivisions, because
    /// the model snapshot lists a column that no migration ever created. Those operations were removed by hand.
    /// </remarks>
    public partial class MakeHockeyMatchJerseyNumberOptional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "JerseyNumber",
                schema: "hockey",
                table: "HockeyMatchActivePlayers",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "JerseyNumber",
                schema: "hockey",
                table: "HockeyMatchActivePlayers",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);
        }
    }
}
