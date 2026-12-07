using DormHub.Application.Dtos;
using DormHub.Application.Services;
using DormHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DormHub.Api.Controllers;

[ApiController]
[Route("api/gate")]
[Authorize(Roles = "Admin,Manager")]
public class GateController : ControllerBase
{
    private readonly GateService _gate;
    public GateController(GateService gate) => _gate = gate;

    /// <summary>Scan a QR token at the gate. Always returns 200 with Granted true/false; every scan is logged.</summary>
    [HttpPost("scan")]
    [ProducesResponseType(typeof(GateScanResult), StatusCodes.Status200OK)]
    public async Task<ActionResult<GateScanResult>> Scan(GateScanRequest request, CancellationToken ct) =>
        Ok(await _gate.ScanAsync(request, ct));

    /// <summary>Returns the most recent gate access log entries (clamped between 1 and 200).</summary>
    [HttpGet("logs")]
    [ProducesResponseType(typeof(List<GateAccessLog>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<GateAccessLog>>> Logs([FromQuery] int take = 50, CancellationToken ct = default) =>
        Ok(await _gate.RecentLogsAsync(take, ct));
}
