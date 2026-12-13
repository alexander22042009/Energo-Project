using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolEnergyOptimizer.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFloorPlanAndStudentCount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PlanHeight",
                table: "Zones",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PlanWidth",
                table: "Zones",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PlanX",
                table: "Zones",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PlanY",
                table: "Zones",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StudentCount",
                table: "Buildings",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PlanHeight",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "PlanWidth",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "PlanX",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "PlanY",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "StudentCount",
                table: "Buildings");
        }
    }
}
