using DormHub.Application.Abstractions;
using DormHub.Application.Dtos;
using DormHub.Application.Services;
using DormHub.Domain.Entities;
using DormHub.Infrastructure.Persistence;
using DormHub.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DormHub.Tests;

public class FakeClock : IClock
{
    public DateTime UtcNow { get; set; } = new(2026, 11, 14, 3, 0, 0, DateTimeKind.Utc); // 10:00 in Vietnam
}

public class FakeQrRenderer : IQrImageRenderer
{
    public byte[] RenderPng(string content) => new byte[] { 1, 2, 3 };
}

/// <summary>Builds the services on an isolated in-memory database for each test.</summary>
public class TestFixture
{
    public FakeClock Clock { get; } = new();
    public AppDbContext Db { get; }
    public BcryptPasswordHasher Hasher { get; } = new();
    public HmacQrTokenService Qr { get; } =
        new(Options.Create(new QrOptions { Secret = "unit-test-qr-secret-0123456789abcdef" }));
    public JwtTokenService Tokens { get; }

    public AuthService Auth { get; }
    public StudentService Students { get; }
    public RoomService Rooms { get; }
    public ContractService Contracts { get; }
    public InvoiceService Invoices { get; }
    public GateService Gate { get; }

    public TestFixture()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        Db = new AppDbContext(options);

        Tokens = new JwtTokenService(Options.Create(new JwtOptions
        {
            Key = "unit-test-jwt-key-0123456789abcdef0123456789"
        }), Clock);

        Auth = new AuthService(Db, Hasher, Tokens);
        Students = new StudentService(Db, Hasher);
        Rooms = new RoomService(Db, Clock);
        Contracts = new ContractService(Db, Clock, Qr, new FakeQrRenderer());
        Invoices = new InvoiceService(Db, Clock);
        Gate = new GateService(Db, Clock, Qr);
    }

    public DateOnly Today => ((IClock)Clock).Today;

    public async Task<Room> AddRoomAsync(int capacity = 2, decimal price = 300_000m, string number = "A101")
    {
        var building = Db.Buildings.FirstOrDefault() ?? new Building("Block A", null);
        if (Db.Buildings.Find(building.Id) is null) Db.Buildings.Add(building);
        var room = new Room(building.Id, number, capacity, price);
        Db.Rooms.Add(room);
        await Db.SaveChangesAsync();
        return room;
    }

    public async Task<Student> AddStudentAsync(string code)
    {
        var student = new Student(code, "Student " + code, null, null);
        Db.Students.Add(student);
        await Db.SaveChangesAsync();
        return student;
    }

    public Task<ContractDto> AssignAsync(Guid studentId, Guid roomId, int months = 6) =>
        Contracts.CreateAsync(new CreateContractRequest(studentId, roomId, Today, Today.AddMonths(months)));
}
