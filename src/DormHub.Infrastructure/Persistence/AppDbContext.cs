using DormHub.Application.Abstractions;
using DormHub.Domain;
using DormHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Infrastructure.Persistence;

public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<GateAccessLog> GateLogs => Set<GateAccessLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Building>(e =>
        {
            e.ToTable("buildings");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Address).HasMaxLength(250);
            e.HasIndex(x => x.Name).IsUnique();
            e.HasMany(x => x.Rooms).WithOne(r => r.Building).HasForeignKey(r => r.BuildingId);
        });

        b.Entity<Room>(e =>
        {
            e.ToTable("rooms");
            e.HasKey(x => x.Id);
            e.Property(x => x.Number).HasMaxLength(20).IsRequired();
            e.Property(x => x.MonthlyPrice).HasPrecision(18, 0);
            e.Property(x => x.LastElectricReading).HasPrecision(18, 2);
            e.Property(x => x.LastWaterReading).HasPrecision(18, 2);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => new { x.BuildingId, x.Number }).IsUnique();
        });

        b.Entity<Student>(e =>
        {
            e.ToTable("students");
            e.HasKey(x => x.Id);
            e.Property(x => x.StudentCode).HasMaxLength(30).IsRequired();
            e.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            e.Property(x => x.Email).HasMaxLength(150);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.HasIndex(x => x.StudentCode).IsUnique();
        });

        b.Entity<Contract>(e =>
        {
            e.ToTable("contracts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Room).WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
            // Database-level guard: at most one Active contract per student.
            e.HasIndex(x => x.StudentId).IsUnique().HasFilter("\"Status\" = 'Active'");
            e.HasIndex(x => x.RoomId);
        });

        b.Entity<Invoice>(e =>
        {
            e.ToTable("invoices");
            e.HasKey(x => x.Id);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ElectricKwh).HasPrecision(18, 2);
            e.Property(x => x.WaterM3).HasPrecision(18, 2);
            e.Property(x => x.ElectricAmount).HasPrecision(18, 0);
            e.Property(x => x.WaterAmount).HasPrecision(18, 0);
            e.Property(x => x.RoomFee).HasPrecision(18, 0);
            e.Property(x => x.TotalAmount).HasPrecision(18, 0);
            e.HasOne(x => x.Contract).WithMany().HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.ContractId, x.Month, x.Year }).IsUnique();
        });

        b.Entity<AppUser>(e =>
        {
            e.ToTable("users");
            e.HasKey(x => x.Id);
            e.Property(x => x.Username).HasMaxLength(50).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(100).IsRequired();
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Username).IsUnique();
        });

        b.Entity<GateAccessLog>(e =>
        {
            e.ToTable("gate_access_logs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Reason).HasMaxLength(200);
            e.HasIndex(x => x.ScannedAtUtc);
        });
    }
}
