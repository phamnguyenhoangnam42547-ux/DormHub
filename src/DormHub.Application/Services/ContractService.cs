using System.Data;
using DormHub.Application.Abstractions;
using DormHub.Application.Dtos;
using DormHub.Domain;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Application.Services;

public class ContractService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly IQrTokenService _qr;
    private readonly IQrImageRenderer _renderer;

    public ContractService(IAppDbContext db, IClock clock, IQrTokenService qr, IQrImageRenderer renderer)
    {
        _db = db;
        _clock = clock;
        _qr = qr;
        _renderer = renderer;
    }

    /// <summary>
    /// Assigns a student to a room by creating a contract.
    /// Rules: room never exceeds capacity; a student holds at most one effective contract.
    /// Runs in a serializable transaction on relational providers to prevent two concurrent
    /// requests from filling the same last bed.
    /// </summary>
    public async Task<ContractDto> CreateAsync(CreateContractRequest request, CancellationToken ct = default)
    {
        var useTransaction = _db.Database.IsRelational();
        var tx = useTransaction ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        try
        {
            var today = _clock.Today;

            var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == request.StudentId, ct)
                ?? throw new NotFoundException("Student not found.");
            var room = await _db.Rooms.FirstOrDefaultAsync(r => r.Id == request.RoomId, ct)
                ?? throw new NotFoundException("Room not found.");

            var overdueContracts = await _db.Contracts
                .Where(c => c.StudentId == student.Id && c.Status == ContractStatus.Active && c.EndDate < today)
                .ToListAsync(ct);
            if (overdueContracts.Count > 0)
            {
                // Persist Expired before inserting a new Active row so the DB filtered unique index never fails.
                foreach (var overdue in overdueContracts)
                    overdue.MarkExpired();
                await _db.SaveChangesAsync(ct);
            }

            var hasActive = await _db.Contracts.AnyAsync(
                c => c.StudentId == student.Id && c.Status == ContractStatus.Active, ct);
            if (hasActive)
                throw new BusinessRuleException($"Student {student.StudentCode} already has an active contract.");

            var occupied = await _db.Contracts.CountAsync(
                c => c.RoomId == room.Id && c.Status == ContractStatus.Active && c.EndDate >= today, ct);
            room.EnsureCanAccommodate(occupied);

            var contract = Contract.Create(student.Id, room.Id, request.StartDate, request.EndDate, today);
            _db.Contracts.Add(contract);
            await _db.SaveChangesAsync(ct);
            if (tx is not null) await tx.CommitAsync(ct);

            return await GetAsync(contract.Id, ct);
        }
        finally
        {
            if (tx is not null) await tx.DisposeAsync();
        }
    }

    public async Task<List<ContractDto>> ListAsync(ContractStatus? status, Guid? studentId, CancellationToken ct = default)
    {
        var query = _db.Contracts.AsQueryable();
        if (status is not null) query = query.Where(c => c.Status == status);
        if (studentId is not null) query = query.Where(c => c.StudentId == studentId);

        return await query.OrderByDescending(c => c.StartDate).Select(Projection).ToListAsync(ct);
    }

    public async Task<ContractDto> GetAsync(Guid id, CancellationToken ct = default) =>
        await _db.Contracts.Where(c => c.Id == id).Select(Projection).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("Contract not found.");

    public async Task<ContractDto> TerminateAsync(Guid id, CancellationToken ct = default)
    {
        var contract = await FindAsync(id, ct);
        contract.Terminate(_clock.Today);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<ContractDto> RenewAsync(Guid id, RenewContractRequest request, CancellationToken ct = default)
    {
        var contract = await FindAsync(id, ct);
        if (contract.Status == ContractStatus.Active && contract.EndDate < _clock.Today)
        {
            contract.MarkExpired();
            await _db.SaveChangesAsync(ct);
        }
        contract.Renew(request.NewEndDate);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    /// <summary>Marks every active contract past its end date as expired. Returns how many changed.</summary>
    public async Task<int> ExpireOverdueAsync(CancellationToken ct = default)
    {
        var today = _clock.Today;
        var overdue = await _db.Contracts
            .Where(c => c.Status == ContractStatus.Active && c.EndDate < today)
            .ToListAsync(ct);
        if (overdue.Count == 0)
            return 0;

        foreach (var c in overdue) c.MarkExpired();
        await _db.SaveChangesAsync(ct);
        return overdue.Count;
    }

    /// <summary>Issues the signed gate QR token. A student may only request the token of their own contract.</summary>
    public async Task<QrTokenDto> GetQrTokenAsync(Guid contractId, Guid? requesterStudentId, CancellationToken ct = default)
    {
        var contract = await FindAsync(contractId, ct);
        if (requesterStudentId is not null && contract.StudentId != requesterStudentId)
            throw new ForbiddenException("You can only view the QR code of your own contract.");
        if (!contract.IsInEffectOn(_clock.Today))
            throw new BusinessRuleException("Contract is not in effect; no QR code can be issued.");

        var expires = contract.QrExpiresAtUtc();
        return new QrTokenDto(_qr.Issue(contract.Id, expires), expires);
    }

    public async Task<byte[]> GetQrPngAsync(Guid contractId, Guid? requesterStudentId, CancellationToken ct = default)
    {
        var token = await GetQrTokenAsync(contractId, requesterStudentId, ct);
        return _renderer.RenderPng(token.Token);
    }

    private async Task<Contract> FindAsync(Guid id, CancellationToken ct) =>
        await _db.Contracts.FirstOrDefaultAsync(c => c.Id == id, ct)
        ?? throw new NotFoundException("Contract not found.");

    private static readonly System.Linq.Expressions.Expression<Func<Contract, ContractDto>> Projection = c =>
        new ContractDto(c.Id, c.StudentId, c.Student!.StudentCode, c.Student.FullName,
            c.RoomId, c.Room!.Building!.Name, c.Room.Number, c.StartDate, c.EndDate, c.Status, c.TerminatedOn);
}
