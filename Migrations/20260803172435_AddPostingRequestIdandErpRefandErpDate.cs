using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NCBA.API.Migrations
{
    /// <inheritdoc />
    public partial class AddPostingRequestIdandErpRefandErpDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ErpDate",
                table: "PaymentNotifications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ErpRef",
                table: "PaymentNotifications",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PostingRequestId",
                table: "PaymentNotifications",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ErpDate",
                table: "PaymentNotifications");

            migrationBuilder.DropColumn(
                name: "ErpRef",
                table: "PaymentNotifications");

            migrationBuilder.DropColumn(
                name: "PostingRequestId",
                table: "PaymentNotifications");
        }
    }
}
