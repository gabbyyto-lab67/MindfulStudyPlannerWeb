using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MindfulStudyPlannerWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGradeToExamm : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Grade",
                table: "Exams",
                type: "decimal(18,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Grade",
                table: "Exams");
        }
    }
}
