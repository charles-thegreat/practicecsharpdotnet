using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlantMaintenance.Api.Data.Migrations.Sqlite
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
                type: "INTEGER",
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
