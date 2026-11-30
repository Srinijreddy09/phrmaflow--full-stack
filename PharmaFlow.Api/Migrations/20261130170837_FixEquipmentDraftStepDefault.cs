using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmaFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class FixEquipmentDraftStepDefault : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE dev.equipment SET draft_step = 1 WHERE draft_step < 1 OR draft_step > 4;");

            migrationBuilder.AlterColumn<int>(
                name: "draft_step",
                schema: "dev",
                table: "equipment",
                type: "integer",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "integer");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "draft_step",
                schema: "dev",
                table: "equipment",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 1);
        }
    }
}
