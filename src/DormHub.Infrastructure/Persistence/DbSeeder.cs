using DormHub.Application.Abstractions;
using DormHub.Domain;
using DormHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Infrastructure.Persistence;

/// <summary>Creates demo data and one sample account per role. Runs only on an empty database.</summary>
public static class DbSeeder
{
    public const string AdminPassword = "Admin@123";
    public const string ManagerPassword = "Manager@123";
    public const string StudentPassword = "Student@123";

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher, IClock clock)
    {
        if (await db.Users.AnyAsync()) return;

        db.Users.Add(new AppUser("admin", hasher.Hash(AdminPassword), UserRole.Admin));
        db.Users.Add(new AppUser("manager", hasher.Hash(ManagerPassword), UserRole.Manager));

        var a = new Building("Block A", "Dong Thap University campus, male dormitory");
        var b = new Building("Block B", "Dong Thap University campus, female dormitory");
        db.Buildings.AddRange(a, b);

        var rooms = new List<Room>
        {
            new(a.Id, "A101", 4, 300_000m),
            new(a.Id, "A102", 4, 300_000m),
            new(a.Id, "A201", 6, 250_000m),
            new(b.Id, "B101", 4, 320_000m),
            new(b.Id, "B102", 2, 450_000m)
        };
        db.Rooms.AddRange(rooms);

        var students = new[]
        {
            new Student("SV001", "Nguyen Van An", "sv001@example.com", "0900000001"),
            new Student("SV002", "Tran Thi Binh", "sv002@example.com", "0900000002"),
            new Student("SV003", "Le Van Cuong", "sv003@example.com", "0900000003")
        };
        db.Students.AddRange(students);
        foreach (var s in students)
            db.Users.Add(new AppUser(s.StudentCode, hasher.Hash(StudentPassword), UserRole.Student, s.Id));

        var today = clock.Today;
        db.Contracts.Add(Contract.Create(students[0].Id, rooms[0].Id, today.AddDays(-30), today.AddMonths(5), today));
        db.Contracts.Add(Contract.Create(students[1].Id, rooms[3].Id, today.AddDays(-10), today.AddMonths(4), today));

        await db.SaveChangesAsync();
    }
}
