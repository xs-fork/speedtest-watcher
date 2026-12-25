using Microsoft.EntityFrameworkCore.Migrations;

namespace SpeedtestWatcher.Application.Data.Migrations;

public partial class AddPerformanceIndexes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_speedtests_created_id",
            table: "speedtests",
            columns: ["created", "id"]);

        migrationBuilder.CreateIndex(
            name: "IX_speedtests_status_created",
            table: "speedtests",
            columns: ["status", "created"]);

        migrationBuilder.CreateIndex(
            name: "IX_outages_endedAt",
            table: "outages",
            column: "endedAt");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_speedtests_created_id",
            table: "speedtests");

        migrationBuilder.DropIndex(
            name: "IX_speedtests_status_created",
            table: "speedtests");

        migrationBuilder.DropIndex(
            name: "IX_outages_endedAt",
            table: "outages");
    }
}
