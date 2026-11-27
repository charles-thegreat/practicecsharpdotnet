using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlantMaintenance.Api.Data.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class AddDowntimeMinutes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DowntimeMinutes",
                table: "WorkOrders",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DowntimeMinutes",
                table: "WorkOrders");
        }
    }
}
