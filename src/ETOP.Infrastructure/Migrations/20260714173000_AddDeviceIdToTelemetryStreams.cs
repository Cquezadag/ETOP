using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ETOP.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDeviceIdToTelemetryStreams : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DeviceId",
                schema: "devices",
                table: "TelemetryStreams",
                type: "uuid",
                nullable: false,
                defaultValue: Guid.Empty);

            migrationBuilder.CreateIndex(
                name: "IX_TelemetryStreams_DeviceId",
                schema: "devices",
                table: "TelemetryStreams",
                column: "DeviceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TelemetryStreams_DeviceId",
                schema: "devices",
                table: "TelemetryStreams");

            migrationBuilder.DropColumn(
                name: "DeviceId",
                schema: "devices",
                table: "TelemetryStreams");
        }
    }
}
