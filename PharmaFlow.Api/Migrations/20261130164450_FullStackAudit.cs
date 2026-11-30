using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmaFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class FullStackAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "draft_step",
                schema: "dev",
                table: "equipment",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "draft_step",
                schema: "dev",
                table: "equipment");
        }
    }
}
