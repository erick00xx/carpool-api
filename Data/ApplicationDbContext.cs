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
    public DbSet<RideRating> RideRatings { get; set; }
    public DbSet<Agreement> Agreements { get; set; }
    public DbSet<CampusTrip> CampusTrips { get; set; }
    public DbSet<CampusTripPassenger> CampusTripPassengers { get; set; }
    public DbSet<UniversityBus> UniversityBuses { get; set; }
    public DbSet<News> News { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Dni)
            .IsUnique();

        modelBuilder.Entity<User>()
            .HasIndex(u => u.GoogleId)
            .IsUnique();

        modelBuilder.Entity<RidePassenger>()
            .HasIndex(rp => new { rp.UserId, rp.RideId })
            .IsUnique();

        modelBuilder.Entity<RouteFare>()
            .HasIndex(rf => new { rf.OriginStopPointId, rf.DestinationStopPointId })
            .IsUnique();

        modelBuilder.Entity<RideRating>()
            .HasIndex(rr => new { rr.RideId, rr.EvaluatorUserId, rr.TargetUserId })
            .IsUnique();

        modelBuilder.Entity<RideRating>()
            .HasOne(rr => rr.EvaluatorUser)
            .WithMany()
            .HasForeignKey(rr => rr.EvaluatorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RideRating>()
            .HasOne(rr => rr.TargetUser)
            .WithMany()
            .HasForeignKey(rr => rr.TargetUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CampusTrip>()
            .HasOne(ct => ct.DriverUser)
            .WithMany()
            .HasForeignKey(ct => ct.DriverUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CampusTrip>()
            .HasOne(ct => ct.University)
            .WithMany()
            .HasForeignKey(ct => ct.UniversityId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CampusTripPassenger>()
            .HasOne(ctp => ctp.PassengerUser)
            .WithMany()
            .HasForeignKey(ctp => ctp.PassengerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CampusTripPassenger>()
            .HasOne(ctp => ctp.CampusTrip)
            .WithMany(ct => ct.Passengers)
            .HasForeignKey(ctp => ctp.CampusTripId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<CampusTripPassenger>()
            .HasOne(ctp => ctp.University)
            .WithMany()
            .HasForeignKey(ctp => ctp.UniversityId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<UniversityBus>()
            .HasOne(ub => ub.University)
            .WithMany()
            .HasForeignKey(ub => ub.UniversityId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<UniversityBus>()
            .HasOne(ub => ub.User)
            .WithMany()
            .HasForeignKey(ub => ub.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<News>()
            .HasOne(n => n.University)
            .WithMany()
            .HasForeignKey(n => n.UniversityId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
