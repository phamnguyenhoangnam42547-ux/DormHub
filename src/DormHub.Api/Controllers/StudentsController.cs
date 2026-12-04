using DormHub.Application.Dtos;
using DormHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DormHub.Api.Controllers;

[ApiController]
[Route("api/students")]
[Authorize(Roles = "Admin,Manager")]
public class StudentsController : ControllerBase
{
    private readonly StudentService _students;
    public StudentsController(StudentService students) => _students = students;

    /// <summary>Register a student and create the student's login (username = student code).</summary>
    [HttpPost]
    public async Task<ActionResult<StudentDto>> Create(CreateStudentRequest request, CancellationToken ct)
    {
        var student = await _students.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = student.Id }, student);
    }

    [HttpGet]
    public async Task<ActionResult<List<StudentDto>>> List([FromQuery] string? search, CancellationToken ct) =>
        Ok(await _students.ListAsync(search, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<StudentDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await _students.GetAsync(id, ct));
}
