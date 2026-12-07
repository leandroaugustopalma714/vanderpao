using Distribuidora.Api.Data;
using Distribuidora.Api.Entities;
using Distribuidora.Core.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Distribuidora.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/payment-methods")]
public sealed class PaymentMethodsController(DistribuidoraDbContext database) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PaymentMethodDto>>> GetAll([FromQuery] bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        if (!User.IsInRole("Admin")) activeOnly = true;
        var query = database.PaymentMethods.AsNoTracking();
        if (activeOnly) query = query.Where(method => method.Active);
        return Ok(await query.OrderBy(method => method.Name).Select(method => new PaymentMethodDto(method.Id, method.Name, method.Active)).ToListAsync(cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PaymentMethodDto>> Create(SavePaymentMethodRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (name.Length is < 2 or > 30) return BadRequest(new { message = "O nome deve ter entre 2 e 30 caracteres." });
        if (await database.PaymentMethods.AnyAsync(method => method.Name.ToUpper() == name.ToUpper(), cancellationToken))
            return Conflict(new { message = "Essa forma de pagamento já existe." });
        var method = new PaymentMethod { Name = name };
        database.PaymentMethods.Add(method);
        await database.SaveChangesAsync(cancellationToken);
        return Ok(new PaymentMethodDto(method.Id, method.Name, method.Active));
    }

    [HttpPatch("{id:int}/active")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SetActive(int id, SetPaymentMethodActiveRequest request, CancellationToken cancellationToken)
    {
        var method = await database.PaymentMethods.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (method is null) return NotFound();
        method.Active = request.Active;
        await database.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

public sealed record SetPaymentMethodActiveRequest(bool Active);
