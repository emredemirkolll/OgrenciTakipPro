using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OgrenciTakip.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddExamFieldAndTotal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Field",
                table: "ExamResults",
                type: "TEXT",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TotalQuestions",
                table: "ExamResults",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Field",
                table: "ExamResults");

            migrationBuilder.DropColumn(
                name: "TotalQuestions",
                table: "ExamResults");
        }
    }
}
