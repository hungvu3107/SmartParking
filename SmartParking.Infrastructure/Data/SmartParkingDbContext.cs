using Microsoft.EntityFrameworkCore;
using SmartParking.Domain.DomainModels;

namespace SmartParking.Infrastructure.Data
{
    public class SmartParkingDbContext : DbContext
    {
        public DbSet<Vehicle> Vehicles { get; set; }
        public DbSet<ParkingSlot> ParkingSlots { get; set; }
        public DbSet<ParkingSession> ParkingSessions { get; set; }

        protected override void OnConfiguring(
            DbContextOptionsBuilder optionsBuilder)
        {
           optionsBuilder.UseSqlite(
    @"Data Source=C:\Users\Dell\Documents\SmartParking\smartparking_ef.db"
);
        }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            // Vehicle
            modelBuilder.Entity<Vehicle>()
                .HasKey(v => v.ID);

            modelBuilder.Entity<Vehicle>()
                .HasIndex(v => v.LicensePlate)
                .IsUnique();

            // ParkingSlot
            modelBuilder.Entity<ParkingSlot>()
                .HasKey(s => s.ID);

            modelBuilder.Entity<ParkingSlot>()
                .HasIndex(s => s.SlotNumber)
                .IsUnique();

            // ParkingSession
            modelBuilder.Entity<ParkingSession>()
                .HasKey(s => s.ID);

            modelBuilder.Entity<ParkingSession>()
                .Property(s => s.ID)
                .ValueGeneratedOnAdd();

            modelBuilder.Entity<ParkingSession>()
                .HasOne<Vehicle>()
                .WithMany()
                .HasForeignKey(s => s.VehicleID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ParkingSession>()
                .HasOne<ParkingSlot>()
                .WithMany()
                .HasForeignKey(s => s.ParkingSlot)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ParkingSession>()
                .Property(s => s.ParkingSlot)
                .HasColumnName("ParkingSlotID");
        }
    }
}