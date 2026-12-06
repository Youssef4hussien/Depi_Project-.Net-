using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ParkSmart_MVC.Models;

namespace ParkSmart_MVC.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Garage> Garages => Set<Garage>();
    public DbSet<Floor> Floors => Set<Floor>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<ParkingSlot> ParkingSlots => Set<ParkingSlot>();
    public DbSet<PricingRule> PricingRules => Set<PricingRule>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<ParkingSession> ParkingSessions => Set<ParkingSession>();
    public DbSet<Invoice> Invoices => Set<Invoice>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<ParkingSlot>().HasIndex(s => new { s.SectionId, s.SlotNumber }).IsUnique();
        b.Entity<ParkingSlot>().HasIndex(s => new { s.SectionId, s.Status });
        b.Entity<Reservation>().HasIndex(r => new { r.Status, r.ExpiresAt });

        b.Entity<ParkingSession>().HasOne(s => s.Reservation)
            .WithOne(r => r.Session).HasForeignKey<ParkingSession>(s => s.ReservationId);
        b.Entity<Invoice>().HasOne(i => i.Session)
            .WithOne(s => s.Invoice).HasForeignKey<Invoice>(i => i.SessionId);

        // Avoid multiple cascade paths in SQL Server
        b.Entity<Reservation>().HasOne(r => r.Slot).WithMany().OnDelete(DeleteBehavior.Restrict);
        b.Entity<Reservation>().HasOne(r => r.Vehicle).WithMany().OnDelete(DeleteBehavior.Restrict);
        b.Entity<Reservation>().HasOne(r => r.User).WithMany().OnDelete(DeleteBehavior.Restrict);

        b.Entity<PricingRule>().Property(p => p.HourlyRate).HasPrecision(10, 2);
        b.Entity<PricingRule>().Property(p => p.PenaltyPerHour).HasPrecision(10, 2);
        b.Entity<Invoice>().Property(i => i.Amount).HasPrecision(10, 2);
        b.Entity<Invoice>().Property(i => i.Penalty).HasPrecision(10, 2);
        b.Entity<Invoice>().Property(i => i.Total).HasPrecision(10, 2);
    }
}
