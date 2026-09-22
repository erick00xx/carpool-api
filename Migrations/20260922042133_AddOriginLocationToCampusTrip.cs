using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarpoolApi.Migrations
{
    /// <inheritdoc />
    public partial class AddOriginLocationToCampusTrip : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "OriginLatitude",
                table: "CampusTrips",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "OriginLongitude",
                table: "CampusTrips",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginReference",
                table: "CampusTrips",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OriginLatitude",
                table: "CampusTrips");

            migrationBuilder.DropColumn(
                name: "OriginLongitude",
                table: "CampusTrips");

            migrationBuilder.DropColumn(
                name: "OriginReference",
                table: "CampusTrips");
        }
    }
}
