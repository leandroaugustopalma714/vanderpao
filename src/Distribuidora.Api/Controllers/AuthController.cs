using Distribuidora.Api.Data;
using Distribuidora.Api.Entities;
using Distribuidora.Api.Services;
using Distribuidora.Core.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace Distribuidora.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    DistribuidoraDbContext database,
    IPasswordHasher<UserAccount> passwordHasher,
    AccessTokenService tokens) : ControllerBase
{
    [Authorize]
    [HttpGet("me")]
    public ActionResult<object> Me() => Ok(new
    {
        UserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
        Name = User.Identity?.Name,
        Role = User.FindFirstValue(ClaimTypes.Role)
    });

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrEmpty(request.Password))
            return Unauthorized(new { message = "Login ou senha inválidos." });

        var login = request.Login.Trim().ToUpperInvariant();
        var user = await database.Users.FirstOrDefaultAsync(item => item.Login == login, cancellationToken);
        if (user is null || !user.Active ||
            passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Login ou senha inválidos." });

        return Ok(new LoginResponse(user.Id, tokens.Issue(user), user.Name, user.Role));
    }
}

