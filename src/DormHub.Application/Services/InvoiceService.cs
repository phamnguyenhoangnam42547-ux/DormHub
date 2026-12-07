using DormHub.Application.Abstractions;
using DormHub.Application.Dtos;
using DormHub.Domain;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Application.Services;

public class InvoiceService
{
    private const int PaymentGraceDays = 15;

    private readonly IAppDbContext _db;
    private readonly IClock _clock;

    public InvoiceService(IAppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    /// <summary>
    /// Reads the room meters for a month, prices the whole room's consumption
    /// (progressive electricity tiers + water) and splits it equally among the residents
    /// whose contracts overlap that month. One invoice per resident per month.
    /// </summary>
    public async Task<List<InvoiceDto>> GenerateForRoomAsync(GenerateInvoicesRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Month is < 1 or > 12)
            throw new BusinessRuleException("Month must be between 1 and 12.");

        var room = await _db.Rooms.FirstOrDefaultAsync(r => r.Id == request.RoomId, ct)
            ?? throw new NotFoundException("Room not found.");

        var firstDay = new DateOnly(request.Year, request.Month, 1);
        var lastDay = firstDay.AddMonths(1).AddDays(-1);

        var contractIds = await _db.Contracts
            .Where(c => c.RoomId == room.Id && c.Status != ContractStatus.Terminated
                        && c.StartDate <= lastDay && c.EndDate >= firstDay)
            .Select(c => c.Id)
            .ToListAsync(ct);
        if (contractIds.Count == 0)
            throw new BusinessRuleException("No resident lived in this room during the selected month.");

        if (await _db.Invoices.AnyAsync(i => contractIds.Contains(i.ContractId)
                                             && i.Month == request.Month && i.Year == request.Year, ct))
            throw new BusinessRuleException($"Invoices for room {room.Number} in {request.Month}/{request.Year} already exist.");

        var kwh = request.ElectricReading - room.LastElectricReading;
        var m3 = request.WaterReading - room.LastWaterReading;
        if (kwh < 0 || m3 < 0)
            throw new BusinessRuleException("New meter readings cannot be lower than the previous readings.");

        var electricTotal = BillingCalculator.ElectricityAmount(kwh);
        var waterTotal = BillingCalculator.WaterAmount(m3);
        var count = contractIds.Count;
        var due = _clock.Today.AddDays(PaymentGraceDays);

        var invoices = contractIds.Select(contractId => Invoice.Create(
            contractId, request.Month, request.Year,
            Math.Round(kwh / count, 2), Math.Round(m3 / count, 2),
            Math.Round(electricTotal / count, 0), Math.Round(waterTotal / count, 0),
            room.MonthlyPrice, due)).ToList();

        room.RecordReadings(request.ElectricReading, request.WaterReading);
        _db.Invoices.AddRange(invoices);
        await _db.SaveChangesAsync(ct);

        var createdIds = invoices.Select(x => x.Id).ToList();
        return await _db.Invoices.Where(i => createdIds.Contains(i.Id))
            .Select(Projection).ToListAsync(ct);
    }

    public async Task<List<InvoiceDto>> ListAsync(int? month, int? year, InvoiceStatus? status, Guid? studentId,
        CancellationToken ct = default)
    {
        var query = _db.Invoices.AsQueryable();
        if (month is not null) query = query.Where(i => i.Month == month);
        if (year is not null) query = query.Where(i => i.Year == year);
        if (status is not null) query = query.Where(i => i.Status == status);
        if (studentId is not null) query = query.Where(i => i.Contract!.StudentId == studentId);

        return await query.OrderByDescending(i => i.Year).ThenByDescending(i => i.Month)
            .Select(Projection).ToListAsync(ct);
    }

    public async Task<InvoiceDto> GetAsync(Guid id, Guid? requesterStudentId, CancellationToken ct = default)
    {
        var invoice = await _db.Invoices.Include(i => i.Contract).FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new NotFoundException("Invoice not found.");
        if (requesterStudentId is not null && invoice.Contract!.StudentId != requesterStudentId)
            throw new ForbiddenException("You can only view your own invoices.");

        return await _db.Invoices.Where(i => i.Id == id).Select(Projection).FirstAsync(ct);
    }

    public async Task<InvoiceDto> PayAsync(Guid id, CancellationToken ct = default)
    {
        var invoice = await _db.Invoices.FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new NotFoundException("Invoice not found.");
        invoice.MarkPaid(_clock.UtcNow);
        await _db.SaveChangesAsync(ct);
        return await _db.Invoices.Where(i => i.Id == id).Select(Projection).FirstAsync(ct);
    }

    private static readonly System.Linq.Expressions.Expression<Func<Invoice, InvoiceDto>> Projection = i =>
        new InvoiceDto(i.Id, i.ContractId, i.Contract!.Student!.StudentCode, i.Contract.Student.FullName,
            i.Contract.Room!.Building!.Name, i.Contract.Room.Number, i.Month, i.Year,
            i.ElectricKwh, i.WaterM3, i.ElectricAmount, i.WaterAmount, i.RoomFee, i.TotalAmount,
            i.Status, i.DueDate, i.PaidAtUtc);
}
