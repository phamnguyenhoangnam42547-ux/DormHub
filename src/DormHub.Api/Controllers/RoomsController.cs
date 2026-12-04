using DormHub.Application.Dtos;
using DormHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DormHub.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize(Roles = "Admin,Manager")]
public class RoomsController : ControllerBase
{
    private readonly RoomService _rooms;
    public RoomsController(RoomService rooms) => _rooms = rooms;

    [HttpGet("buildings")]
    public async Task<ActionResult<List<BuildingDto>>> ListBuildings(CancellationToken ct) =>
        Ok(await _rooms.ListBuildingsAsync(ct));

    [HttpPost("buildings")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<BuildingDto>> CreateBuilding(CreateBuildingRequest request, CancellationToken ct) =>
        Ok(await _rooms.CreateBuildingAsync(request, ct));

    /// <summary>List rooms with live occupancy; set onlyWithVacancy=true to see rooms that can still take residents.</summary>
    [HttpGet("rooms")]
    public async Task<ActionResult<List<RoomDto>>> List([FromQuery] bool onlyWithVacancy, [FromQuery] Guid? buildingId,
        CancellationToken ct) => Ok(await _rooms.ListAsync(onlyWithVacancy, buildingId, ct));

    [HttpGet("rooms/{id:guid}")]
    public async Task<ActionResult<RoomDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await _rooms.GetAsync(id, ct));

    [HttpPost("rooms")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<RoomDto>> Create(CreateRoomRequest request, CancellationToken ct)
    {
        var room = await _rooms.CreateRoomAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = room.Id }, room);
    }

    [HttpPatch("rooms/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<RoomDto>> Update(Guid id, UpdateRoomRequest request, CancellationToken ct) =>
        Ok(await _rooms.UpdateAsync(id, request, ct));
}
