using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UserSampleApi.Data.Migrations
{
    public partial class ChangeUsersCreatedAtOffset : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // If foreign keys block TRUNCATE, use DELETE FROM [dbo].[Users]; instead.
            migrationBuilder.Sql("DELETE FROM [dbo].[Users];");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "CreatedAt",
                schema: "dbo",
                table: "Users",
                type: "datetimeoffset",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "dbo",
                table: "Users",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "datetimeoffset");
        }
    }
}