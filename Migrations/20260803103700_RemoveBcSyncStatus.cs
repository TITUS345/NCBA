using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NCBA.API.Migrations
{
    /// <inheritdoc />
    public partial class RemoveBcSyncStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BcSyncStatus",
                table: "PaymentNotifications");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BcSyncStatus",
                table: "PaymentNotifications",
                type: "text",
                nullable: false,
                defaultValue: "");
        }
    }
}
