using DormHub.Application.Abstractions;
using DormHub.Application.Dtos;
using DormHub.Domain;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Application.Services;

public class RoomService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;

    public RoomService(IAppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<BuildingDto> CreateBuildingAsync(CreateBuildingRequest request, CancellationToken ct = default)
    {
        var building = new Building(request.Name, request.Address);
        if (await _db.Buildings.AnyAsync(b => b.Name == building.Name, ct))
            throw new BusinessRuleException($"Building {building.Name} already exists.");

        _db.Buildings.Add(building);
        await _db.SaveChangesAsync(ct);
        return new BuildingDto(building.Id, building.Name, building.Address);
    }

    public async Task<List<BuildingDto>> ListBuildingsAsync(CancellationToken ct = default) =>
        await _db.Buildings.OrderBy(b => b.Name).Select(b => new BuildingDto(b.Id, b.Name, b.Address)).ToListAsync(ct);

    public async Task<RoomDto> CreateRoomAsync(CreateRoomRequest request, CancellationToken ct = default)
    {
        var room = new Room(request.BuildingId, request.Number, request.Capacity, request.MonthlyPrice);
        if (!await _db.Buildings.AnyAsync(b => b.Id == room.BuildingId, ct))
            throw new NotFoundException("Building not found.");
        if (await _db.Rooms.AnyAsync(r => r.BuildingId == room.BuildingId && r.Number == room.Number, ct))
            throw new BusinessRuleException($"Room {room.Number} already exists in this building.");

        _db.Rooms.Add(room);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(room.Id, ct);
    }

    public async Task<List<RoomDto>> ListAsync(bool onlyWithVacancy, Guid? buildingId, CancellationToken ct = default)
    {
        var today = _clock.Today;
        var query = _db.Rooms.AsQueryable();
        if (buildingId is not null)
            query = query.Where(r => r.BuildingId == buildingId);

        var rooms = await query
            .OrderBy(r => r.Building!.Name).ThenBy(r => r.Number)
            .Select(r => new RoomDto(r.Id, r.Building!.Name, r.Number, r.Capacity,
                _db.Contracts.Count(c => c.RoomId == r.Id && c.Status == ContractStatus.Active && c.EndDate >= today),
                r.MonthlyPrice, r.Status))
            .ToListAsync(ct);

        return onlyWithVacancy
            ? rooms.Where(r => r.Status == RoomStatus.Available && r.Occupied < r.Capacity).ToList()
            : rooms;
    }

    public async Task<RoomDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var today = _clock.Today;
        return await _db.Rooms.Where(r => r.Id == id)
            .Select(r => new RoomDto(r.Id, r.Building!.Name, r.Number, r.Capacity,
                _db.Contracts.Count(c => c.RoomId == r.Id && c.Status == ContractStatus.Active && c.EndDate >= today),
                r.MonthlyPrice, r.Status))
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Room not found.");
    }

    public async Task<RoomDto> UpdateAsync(Guid id, UpdateRoomRequest request, CancellationToken ct = default)
    {
        var room = await _db.Rooms.FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException("Room not found.");
        var today = _clock.Today;

        if (request.Capacity is not null)
        {
            var occupied = await _db.Contracts.CountAsync(
                c => c.RoomId == id && c.Status == ContractStatus.Active && c.EndDate >= today, ct);
            room.ChangeCapacity(request.Capacity.Value, occupied);
        }
        if (request.Status is not null)
            room.SetStatus(request.Status.Value);

        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }
}
