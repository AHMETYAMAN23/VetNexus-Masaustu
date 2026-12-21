using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetNexus.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class ExoticCheckList : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Eski sütunlarda madde adı tutuluyordu; kontrol listesine karışmasın diye nota taşınır.
            migrationBuilder.Sql("""
                UPDATE ExoticAssessments
                SET Note = LEFT(CONCAT_WS(N' | ', NULLIF(Note, N''), N'Uygun: ' + NULLIF(SuitableSubstances, N''), N'Uygun değil: ' + NULLIF(UnsuitableSubstances, N'')), 500),
                    SuitableSubstances = N'';
                """);

            migrationBuilder.DropColumn(
                name: "CheckMaxDay",
                table: "InseminationSettings");

            migrationBuilder.DropColumn(
                name: "CheckMinDay",
                table: "InseminationSettings");

            migrationBuilder.DropColumn(
                name: "UnsuitableSubstances",
                table: "ExoticAssessments");

            migrationBuilder.RenameColumn(
                name: "SuitableSubstances",
                table: "ExoticAssessments",
                newName: "PassedItems");

            migrationBuilder.AddColumn<string>(
                name: "FailedItems",
                table: "ExoticAssessments",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FailedItems",
                table: "ExoticAssessments");

            migrationBuilder.RenameColumn(
                name: "PassedItems",
                table: "ExoticAssessments",
                newName: "SuitableSubstances");

            migrationBuilder.AddColumn<int>(
                name: "CheckMaxDay",
                table: "InseminationSettings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CheckMinDay",
                table: "InseminationSettings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "UnsuitableSubstances",
                table: "ExoticAssessments",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);
        }
    }
}
