using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventBoard.Api.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceBookingsWithRsvps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EventBookings_Events_EventId",
                table: "EventBookings");

            migrationBuilder.DropForeignKey(
                name: "FK_EventBookings_Users_UserId",
                table: "EventBookings");

            migrationBuilder.DropPrimaryKey(
                name: "PK_EventBookings",
                table: "EventBookings");

            migrationBuilder.DropIndex(
                name: "IX_EventBookings_EventId",
                table: "EventBookings");

            migrationBuilder.DropIndex(
                name: "IX_EventBookings_Status",
                table: "EventBookings");

            migrationBuilder.RenameTable(
                name: "EventBookings",
                newName: "EventRsvps");

            migrationBuilder.RenameColumn(
                name: "BookingDate",
                table: "EventRsvps",
                newName: "RespondedAt");

            migrationBuilder.RenameColumn(
                name: "Status",
                table: "EventRsvps",
                newName: "Response");

            migrationBuilder.RenameIndex(
                name: "IX_EventBookings_UserId",
                table: "EventRsvps",
                newName: "IX_EventRsvps_UserId");

            migrationBuilder.Sql(
                """
                UPDATE [EventRsvps]
                SET [Response] = CASE [Response]
                    WHEN 'Confirmed' THEN 'Yes'
                    WHEN 'Pending' THEN 'Maybe'
                    WHEN 'Cancelled' THEN 'No'
                    WHEN 'Yes' THEN 'Yes'
                    WHEN 'Maybe' THEN 'Maybe'
                    ELSE 'No'
                END;

                WITH [RankedRsvps] AS
                (
                    SELECT [Id],
                           ROW_NUMBER() OVER
                           (
                               PARTITION BY [EventId], [UserId]
                               ORDER BY [RespondedAt] DESC, [Id] DESC
                           ) AS [RowNumber]
                    FROM [EventRsvps]
                )
                DELETE FROM [RankedRsvps] WHERE [RowNumber] > 1;
                """);

            migrationBuilder.AddPrimaryKey(
                name: "PK_EventRsvps",
                table: "EventRsvps",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_EventRsvps_Events_EventId",
                table: "EventRsvps",
                column: "EventId",
                principalTable: "Events",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_EventRsvps_Users_UserId",
                table: "EventRsvps",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_EventRsvps_EventId_UserId",
                table: "EventRsvps",
                columns: new[] { "EventId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EventRsvps_Response",
                table: "EventRsvps",
                column: "Response");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EventRsvps_Events_EventId",
                table: "EventRsvps");

            migrationBuilder.DropForeignKey(
                name: "FK_EventRsvps_Users_UserId",
                table: "EventRsvps");

            migrationBuilder.DropPrimaryKey(
                name: "PK_EventRsvps",
                table: "EventRsvps");

            migrationBuilder.DropIndex(
                name: "IX_EventRsvps_EventId_UserId",
                table: "EventRsvps");

            migrationBuilder.DropIndex(
                name: "IX_EventRsvps_Response",
                table: "EventRsvps");

            migrationBuilder.Sql(
                """
                UPDATE [EventRsvps]
                SET [Response] = CASE [Response]
                    WHEN 'Yes' THEN 'Confirmed'
                    WHEN 'Maybe' THEN 'Pending'
                    ELSE 'Cancelled'
                END;
                """);

            migrationBuilder.RenameColumn(
                name: "RespondedAt",
                table: "EventRsvps",
                newName: "BookingDate");

            migrationBuilder.RenameColumn(
                name: "Response",
                table: "EventRsvps",
                newName: "Status");

            migrationBuilder.RenameTable(
                name: "EventRsvps",
                newName: "EventBookings");

            migrationBuilder.RenameIndex(
                name: "IX_EventRsvps_UserId",
                table: "EventBookings",
                newName: "IX_EventBookings_UserId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_EventBookings",
                table: "EventBookings",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_EventBookings_Events_EventId",
                table: "EventBookings",
                column: "EventId",
                principalTable: "Events",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_EventBookings_Users_UserId",
                table: "EventBookings",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_EventBookings_EventId",
                table: "EventBookings",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_EventBookings_Status",
                table: "EventBookings",
                column: "Status");

        }
    }
}
