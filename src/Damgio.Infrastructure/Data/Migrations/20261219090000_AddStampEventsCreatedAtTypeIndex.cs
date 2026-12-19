using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Damgio.Infrastructure.Data.Migrations;

/// <summary>Supports time-window and event-type filters used by the admin reports.</summary>
[Migration("20261219090000_AddStampEventsCreatedAtTypeIndex")]
public partial class AddStampEventsCreatedAtTypeIndex : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_StampEvents_CreatedAt_Type",
            table: "StampEvents",
            columns: new[] { "CreatedAt", "Type" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_StampEvents_CreatedAt_Type",
            table: "StampEvents");
    }
}
