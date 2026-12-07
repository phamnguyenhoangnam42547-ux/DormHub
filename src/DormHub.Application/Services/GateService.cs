using DormHub.Application.Abstractions;
using DormHub.Application.Dtos;
using DormHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Application.Services;

/// <summary>Validates the signed QR code at the dormitory gate and logs every scan.</summary>
public class GateService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly IQrTokenService _qr;

    public GateService(IAppDbContext db, IClock clock, IQrTokenService qr)
    {
        _db = db;
        _clock = clock;
        _qr = qr;
    }

    /// <summary>Validates a QR token's signature, expiry, and contract status, then records a gate access log.</summary>
    public async Task<GateScanResult> ScanAsync(GateScanRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var now = _clock.UtcNow;
        var (result, payload) = _qr.Validate(request.Token ?? string.Empty, now);

        switch (result)
        {
            case QrValidationResult.Malformed:
                return await DenyAsync(null, "QR code is malformed.", ct);
            case QrValidationResult.BadSignature:
                return await DenyAsync(null, "QR code signature is invalid.", ct);
            case QrValidationResult.Expired:
                return await DenyAsync(payload?.ContractId, "QR code has expired.", ct);
        }

        var contract = await _db.Contracts
            .Include(c => c.Student).Include(c => c.Room).ThenInclude(r => r!.Building)
            .FirstOrDefaultAsync(c => c.Id == payload!.ContractId, ct);

        if (contract is null)
            return await DenyAsync(payload!.ContractId, "Contract does not exist.", ct);
        if (!contract.IsInEffectOn(_clock.Today))
            return await DenyAsync(contract.Id, $"Contract is not in effect (status: {contract.Status}).", ct);

        var room = $"{contract.Room!.Building!.Name}-{contract.Room.Number}";
        _db.GateLogs.Add(new GateAccessLog(contract.Id, now, true, "Access granted."));
        await _db.SaveChangesAsync(ct);
        return new GateScanResult(true, "Access granted.", contract.Student!.StudentCode, contract.Student.FullName, room);
    }

    public async Task<List<GateAccessLog>> RecentLogsAsync(int take, CancellationToken ct = default) =>
        await _db.GateLogs.OrderByDescending(l => l.ScannedAtUtc).Take(Math.Clamp(take, 1, 200)).ToListAsync(ct);

    private async Task<GateScanResult> DenyAsync(Guid? contractId, string reason, CancellationToken ct)
    {
        _db.GateLogs.Add(new GateAccessLog(contractId, _clock.UtcNow, false, reason));
        await _db.SaveChangesAsync(ct);
        return new GateScanResult(false, reason, null, null, null);
    }
}
