using Microsoft.EntityFrameworkCore;
using CarpoolApi.Models;

namespace CarpoolApi.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<University> Universities { get; set; }
    public DbSet<Driver> Drivers { get; set; }
    public DbSet<Vehicle> Vehicles { get; set; }
    public DbSet<StopPoint> StopPoints { get; set; }
    public DbSet<Ride> Rides { get; set; }
    public DbSet<RidePassenger> RidePassengers { get; set; }
    public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }
    public DbSet<RouteFare> RouteFares { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<RidePassenger>()
            .HasIndex(rp => new { rp.UserId, rp.RideId })
            .IsUnique();

        modelBuilder.Entity<RouteFare>()
            .HasIndex(rf => new { rf.OriginStopPointId, rf.DestinationStopPointId })
            .IsUnique();
    }
}
