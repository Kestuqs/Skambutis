using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Skambutis.Migrations
{
    /// <inheritdoc />
    public partial class SmsText : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SmsText",
                table: "Schedules",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SmsText",
                table: "Schedules");
        }
    }
}
