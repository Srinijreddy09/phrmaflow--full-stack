using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmaFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class RepairEmptyPaymentId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE dev.payments SET id = gen_random_uuid() WHERE id = '00000000-0000-0000-0000-000000000000';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
