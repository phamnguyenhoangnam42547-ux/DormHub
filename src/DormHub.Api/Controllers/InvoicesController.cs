using DormHub.Api.Infrastructure;
using DormHub.Application.Dtos;
using DormHub.Application.Services;
using DormHub.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DormHub.Api.Controllers;

[ApiController]
[Route("api")]
public class InvoicesController : ControllerBase
{
    private readonly InvoiceService _invoices;
    public InvoicesController(InvoiceService invoices) => _invoices = invoices;

    /// <summary>Enter a room's meter readings for a month; creates one invoice per resident (progressive electricity tiers).</summary>
    [HttpPost("invoices/generate")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(List<InvoiceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<InvoiceDto>>> Generate(GenerateInvoicesRequest request, CancellationToken ct) =>
        Ok(await _invoices.GenerateForRoomAsync(request, ct));

    /// <summary>Lists invoices filtered by month, year, or payment status.</summary>
    [HttpGet("invoices")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(List<InvoiceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<InvoiceDto>>> List([FromQuery] int? month, [FromQuery] int? year,
        [FromQuery] InvoiceStatus? status, CancellationToken ct) =>
        Ok(await _invoices.ListAsync(month, year, status, null, ct));

    /// <summary>Gets a single invoice; students may only access their own invoices.</summary>
    [HttpGet("invoices/{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<InvoiceDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await _invoices.GetAsync(id, User.StudentId(), ct));

    /// <summary>Record a payment (cash desk).</summary>
    [HttpPost("invoices/{id:guid}/pay")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<InvoiceDto>> Pay(Guid id, CancellationToken ct) =>
        Ok(await _invoices.PayAsync(id, ct));

    /// <summary>The signed-in student's own invoices.</summary>
    [HttpGet("me/invoices")]
    [Authorize(Roles = "Student")]
    [ProducesResponseType(typeof(List<InvoiceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<InvoiceDto>>> Mine(CancellationToken ct) =>
        Ok(await _invoices.ListAsync(null, null, null, User.StudentId(), ct));
}
