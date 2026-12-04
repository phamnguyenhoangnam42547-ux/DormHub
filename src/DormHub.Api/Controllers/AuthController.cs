using DormHub.Application.Dtos;
using DormHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DormHub.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;
    public AuthController(AuthService auth) => _auth = auth;

    /// <summary>Log in and receive a JWT access token.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct) =>
        Ok(await _auth.LoginAsync(request, ct));

    /// <summary>Shows the claims the server sees in your token (useful to debug 401/403).</summary>
    [HttpGet("me")]
    [Authorize]
    public ActionResult Me() => Ok(new
    {
        name = User.Identity?.Name,
        isManager = User.IsInRole("Manager"),
        isAdmin = User.IsInRole("Admin"),
        claims = User.Claims.Select(c => new { c.Type, c.Value })
    });
}
