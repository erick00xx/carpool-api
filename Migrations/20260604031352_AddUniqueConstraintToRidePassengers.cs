using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarpoolApi.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueConstraintToRidePassengers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RidePassengers_UserId",
                table: "RidePassengers");

            migrationBuilder.CreateIndex(
                name: "IX_RidePassengers_UserId_RideId",
                table: "RidePassengers",
                columns: new[] { "UserId", "RideId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RidePassengers_UserId_RideId",
                table: "RidePassengers");

            migrationBuilder.CreateIndex(
                name: "IX_RidePassengers_UserId",
                table: "RidePassengers",
                column: "UserId");
        }
    }
}
