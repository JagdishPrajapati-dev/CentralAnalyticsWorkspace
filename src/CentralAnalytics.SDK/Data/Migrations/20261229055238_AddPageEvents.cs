using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CentralAnalytics.SDK.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPageEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PageEvents",
                schema: "analytics",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ContentId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    Path = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    SessionId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ActorId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    Referrer = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: true),
                    DurationMs = table.Column<int>(type: "int", nullable: true),
                    MetadataJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CorrelationId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    TimestampUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PageEvents", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PageEvents_ApplicationName_ContentType_TimestampUtc",
                schema: "analytics",
                table: "PageEvents",
                columns: new[] { "ApplicationName", "ContentType", "TimestampUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PageEvents_ContentId_EventType_TimestampUtc",
                schema: "analytics",
                table: "PageEvents",
                columns: new[] { "ContentId", "EventType", "TimestampUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PageEvents",
                schema: "analytics");
        }
    }
}
