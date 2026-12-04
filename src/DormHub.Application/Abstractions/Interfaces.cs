using DormHub.Domain;
using DormHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace DormHub.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Building> Buildings { get; }
    DbSet<Room> Rooms { get; }
    DbSet<Student> Students { get; }
    DbSet<Contract> Contracts { get; }
    DbSet<Invoice> Invoices { get; }
    DbSet<AppUser> Users { get; }
    DbSet<GateAccessLog> GateLogs { get; }
    DatabaseFacade Database { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IClock
{
    DateTime UtcNow { get; }

    /// <summary>Current date in Vietnam time (UTC+7).</summary>
    DateOnly Today => DateOnly.FromDateTime(UtcNow.AddHours(7));
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateAccessToken(AppUser user);
}

public record QrPayload(Guid ContractId, DateTime ExpiresAtUtc);

public enum QrValidationResult
{
    Valid,
    Malformed,
    BadSignature,
    Expired
}

public interface IQrTokenService
{
    string Issue(Guid contractId, DateTime expiresAtUtc);
    (QrValidationResult Result, QrPayload? Payload) Validate(string token, DateTime utcNow);
}

public interface IQrImageRenderer
{
    byte[] RenderPng(string content);
}
