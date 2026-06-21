using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NCBA.API.Migrations
{
    /// <inheritdoc />
    public partial class ConfigureBcEnumStringMapping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BcLastError",
                table: "PaymentNotifications",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "BcRetryCount",
                table: "PaymentNotifications",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "BcSyncStatus",
                table: "PaymentNotifications",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "PaymentNotifications",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BcLastError",
                table: "PaymentNotifications");

            migrationBuilder.DropColumn(
                name: "BcRetryCount",
                table: "PaymentNotifications");

            migrationBuilder.DropColumn(
                name: "BcSyncStatus",
                table: "PaymentNotifications");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "PaymentNotifications");
        }
    }
}
