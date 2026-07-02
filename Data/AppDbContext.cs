using Microsoft.EntityFrameworkCore;
using ParkIQ.Api.Models;

namespace ParkIQ.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<ParkingSlot> ParkingSlots => Set<ParkingSlot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.WalletBalance).HasPrecision(10, 2);
        });

        modelBuilder.Entity<Booking>(e =>
        {
            e.HasIndex(b => b.Reference).IsUnique();
            e.Property(b => b.HourlyRate).HasPrecision(10, 2);
            e.Property(b => b.ServiceFee).HasPrecision(10, 2);
            e.HasOne(b => b.User).WithMany(u => u.Bookings).HasForeignKey(b => b.UserId);
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.HasIndex(p => p.TransactionId).IsUnique();
            e.Property(p => p.Amount).HasPrecision(10, 2);
            e.HasOne(p => p.Booking).WithOne(b => b.Payment).HasForeignKey<Payment>(p => p.BookingId);
            e.HasOne(p => p.User).WithMany().HasForeignKey(p => p.UserId);
        });

        // Seed Parking Slots
        var slots = new List<ParkingSlot>();
        var id = 1;
        var rows = new[] { "A", "B", "C", "D" };
        var random = new Random(42); // deterministic

        foreach (var row in rows)
        {
            for (int i = 1; i <= 8; i++)
            {
                var status = SlotStatus.Available;
                var rand = random.Next(100);
                if (rand < 20) status = SlotStatus.Reserved;
                else if (rand < 60) status = SlotStatus.Occupied;

                slots.Add(new ParkingSlot
                {
                    Id = id++,
                    Code = $"{row}{i:D2}",
                    Zone = $"Zone {row}",
                    Floor = "Level B1",
                    Status = status,
                    Type = SlotType.Regular
                });
            }
        }
        modelBuilder.Entity<ParkingSlot>().HasData(slots);
    }
}
