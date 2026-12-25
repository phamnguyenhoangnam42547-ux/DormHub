using DormHub.Api.Infrastructure;
using DormHub.Application.Dtos;
using DormHub.Application.Services;
using DormHub.Domain;
using DormHub.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DormHub.Api.Controllers;

[ApiController]
[Route("api")]
public class ContractsController : ControllerBase
{
    private readonly ContractService _contracts;
    public ContractsController(ContractService contracts) => _contracts = contracts;

    /// <summary>Assign a student to a room (creates a contract). Rejects full rooms and students who already have an active contract.</summary>
    [HttpPost("contracts")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ContractDto>> Create(CreateContractRequest request, CancellationToken ct)
    {
        var contract = await _contracts.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = contract.Id }, contract);
    }

    [HttpGet("contracts")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<List<ContractDto>>> List([FromQuery] ContractStatus? status, [FromQuery] Guid? studentId,
        CancellationToken ct) => Ok(await _contracts.ListAsync(status, studentId, ct));

    [HttpGet("contracts/{id:guid}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ContractDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await _contracts.GetAsync(id, ct));

    [HttpPost("contracts/{id:guid}/terminate")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ContractDto>> Terminate(Guid id, CancellationToken ct) =>
        Ok(await _contracts.TerminateAsync(id, ct));

    [HttpPost("contracts/{id:guid}/renew")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ContractDto>> Renew(Guid id, RenewContractRequest request, CancellationToken ct) =>
        Ok(await _contracts.RenewAsync(id, request, ct));

    /// <summary>Signed QR token for the gate. Students may only request their own contract.</summary>
    [HttpGet("contracts/{id:guid}/qr-token")]
    [Authorize]
    public async Task<ActionResult<QrTokenDto>> QrToken(Guid id, CancellationToken ct) =>
        Ok(await _contracts.GetQrTokenAsync(id, User.StudentId(), ct));

    /// <summary>QR code image (PNG). The code expires with the contract.</summary>
    [HttpGet("contracts/{id:guid}/qr")]
    [Authorize]
    public async Task<IActionResult> QrImage(Guid id, CancellationToken ct) =>
        File(await _contracts.GetQrPngAsync(id, User.StudentId(), ct), "image/png");

    /// <summary>The signed-in student's own contracts.</summary>
    [HttpGet("me/contracts")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<List<ContractDto>>> Mine(CancellationToken ct)
    {
        if (User.StudentId() is not { } studentId)
            throw new ForbiddenException("Student identity is missing from token.");
        return Ok(await _contracts.ListAsync(null, studentId, ct));
    }
}
