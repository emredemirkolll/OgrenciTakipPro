using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OgrenciTakip.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMistakeReviewed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsReviewed",
                table: "AiQuestions",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsReviewed",
                table: "AiQuestions");
        }
    }
}
