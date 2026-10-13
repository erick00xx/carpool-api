using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarpoolApi.Migrations
{
    /// <inheritdoc />
    public partial class AddLocationTrackingToRideAndCampusTrip : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "CurrentLatitude",
                table: "Rides",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "CurrentLongitude",
                table: "Rides",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastLocationUpdate",
                table: "Rides",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "CurrentLatitude",
                table: "CampusTrips",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "CurrentLongitude",
                table: "CampusTrips",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastLocationUpdate",
                table: "CampusTrips",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CurrentLatitude",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "CurrentLongitude",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "LastLocationUpdate",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "CurrentLatitude",
                table: "CampusTrips");

            migrationBuilder.DropColumn(
                name: "CurrentLongitude",
                table: "CampusTrips");

            migrationBuilder.DropColumn(
                name: "LastLocationUpdate",
                table: "CampusTrips");
        }
    }
}
