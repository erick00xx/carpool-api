using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarpoolApi.Migrations
{
    /// <inheritdoc />
    public partial class AddRouteFareAndRidePrice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TotalPrice",
                table: "Rides",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "RouteFares",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OriginStopPointId = table.Column<Guid>(type: "uuid", nullable: false),
                    DestinationStopPointId = table.Column<Guid>(type: "uuid", nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RouteFares", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RouteFares_StopPoints_DestinationStopPointId",
                        column: x => x.DestinationStopPointId,
                        principalTable: "StopPoints",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RouteFares_StopPoints_OriginStopPointId",
                        column: x => x.OriginStopPointId,
                        principalTable: "StopPoints",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RouteFares_DestinationStopPointId",
                table: "RouteFares",
                column: "DestinationStopPointId");

            migrationBuilder.CreateIndex(
                name: "IX_RouteFares_OriginStopPointId_DestinationStopPointId",
                table: "RouteFares",
                columns: new[] { "OriginStopPointId", "DestinationStopPointId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RouteFares");

            migrationBuilder.DropColumn(
                name: "TotalPrice",
                table: "Rides");
        }
    }
}
