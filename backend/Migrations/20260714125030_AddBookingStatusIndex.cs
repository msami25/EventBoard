using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventBoard.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingStatusIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_EventBookings_Status",
                table: "EventBookings",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EventBookings_Status",
                table: "EventBookings");
        }
    }
}
