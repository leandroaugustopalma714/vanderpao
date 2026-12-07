using Distribuidora.Api.Data;
using Distribuidora.Api.Entities;
using Distribuidora.Core.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Distribuidora.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/users")]
public sealed class UsersController(
    DistribuidoraDbContext database,
    IPasswordHasher<UserAccount> passwordHasher) : ControllerBase
{
    [HttpGet("sellers")]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> GetSellers(CancellationToken cancellationToken)
    {
        var sellers = await database.Users.AsNoTracking().Where(user => user.Role == "Seller")
            .OrderBy(user => user.Name)
            .Select(user => new UserDto(user.Id, user.Name, user.Login, user.Role, user.Active))
            .ToListAsync(cancellationToken);
        return Ok(sellers);
    }

    [HttpPost("sellers")]
    public async Task<ActionResult<UserDto>> CreateSeller(CreateSellerRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var login = request.Login.Trim().ToUpperInvariant();
        if (name.Length is < 2 or > 120 || login.Length is < 3 or > 180 || request.Password.Length < 12)
            return BadRequest(new { message = "Informe nome, login e uma senha de pelo menos 12 caracteres." });
        if (await database.Users.AnyAsync(user => user.Login == login, cancellationToken))
            return Conflict(new { message = "Esse login já está cadastrado." });

        var seller = new UserAccount { Name = name, Login = login, Role = "Seller" };
        seller.PasswordHash = passwordHasher.HashPassword(seller, request.Password);
        database.Users.Add(seller);
        await database.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetSellers), new UserDto(seller.Id, seller.Name, seller.Login, seller.Role, seller.Active));
    }

    [HttpPatch("{id:int}/active")]
    public async Task<IActionResult> SetActive(int id, SetUserActiveRequest request, CancellationToken cancellationToken)
    {
        var user = await database.Users.FirstOrDefaultAsync(item => item.Id == id && item.Role == "Seller", cancellationToken);
        if (user is null) return NotFound();
        user.Active = request.Active;
        await database.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

public sealed record SetUserActiveRequest(bool Active);
