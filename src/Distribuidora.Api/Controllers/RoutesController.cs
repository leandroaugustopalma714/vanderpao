using System.Security.Claims;
using Distribuidora.Api.Data;
using Distribuidora.Api.Entities;
using Distribuidora.Core.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Distribuidora.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/routes")]
public sealed class RoutesController(DistribuidoraDbContext database) : ControllerBase
{
    [HttpGet("active")]
    public async Task<ActionResult<ActiveRouteDto>> GetActive([FromQuery] int? sellerId, CancellationToken cancellationToken)
    {
        if (User.IsInRole("Admin"))
        {
            if (sellerId is null or <= 0) return BadRequest(new { message = "Informe o vendedor." });
        }
        else if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var ownId)) return Forbid();
        else sellerId = ownId;

        var sellerIsActive = await database.Users.AnyAsync(user => user.Id == sellerId && user.Role == "Seller" && user.Active, cancellationToken);
        if (!sellerIsActive) return NotFound();
        var plan = await database.RoutePlans.Include(item => item.Items).ThenInclude(item => item.Customer)
            .Where(item => item.SellerId == sellerId && item.EffectiveAtUtc <= DateTime.UtcNow)
            .OrderByDescending(item => item.EffectiveAtUtc).FirstOrDefaultAsync(cancellationToken);

        if (plan is not null)
            return Ok(new ActiveRouteDto(sellerId.Value, plan.EffectiveAtUtc, plan.Id,
                plan.Items.OrderBy(item => item.VisitOrder).Select(ToDto).ToArray()));

        var customers = await database.Customers.AsNoTracking()
            .Where(customer => customer.SellerId == sellerId && customer.Active &&
                (customer.RouteEffectiveAtUtc == null || customer.RouteEffectiveAtUtc <= DateTime.UtcNow))
            .OrderBy(customer => customer.VisitOrder)
            .Select(customer => new RouteVisitDto(customer.Id, customer.TradeName ?? customer.LegalName,
                customer.VisitCode, customer.VisitOrder)).ToListAsync(cancellationToken);
        return Ok(new ActiveRouteDto(sellerId.Value, DateTime.MinValue, null, customers));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("sellers/{sellerId:int}/plans")]
    public async Task<ActionResult<IReadOnlyList<RoutePlanDto>>> GetPlans(int sellerId, CancellationToken cancellationToken)
    {
        var plans = await database.RoutePlans.Include(plan => plan.Items).ThenInclude(item => item.Customer)
            .AsNoTracking().Where(plan => plan.SellerId == sellerId).OrderBy(plan => plan.EffectiveAtUtc)
            .ToListAsync(cancellationToken);
        return Ok(plans.Select(plan => new RoutePlanDto(plan.Id, plan.SellerId, plan.EffectiveAtUtc,
            plan.Items.OrderBy(item => item.VisitOrder).Select(ToDto).ToArray())).ToArray());
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("plans")]
    public async Task<ActionResult<RoutePlanDto>> Schedule(ScheduleRouteRequest request, CancellationToken cancellationToken)
    {
        if (request.EffectiveAtUtc.Kind != DateTimeKind.Utc || request.EffectiveAtUtc < DateTime.UtcNow.AddHours(24))
            return BadRequest(new { message = "A nova rota deve entrar em vigor no mínimo 24 horas depois; envie a data em UTC." });
        if (request.Entries is null || request.Entries.Count == 0 || request.Entries.Any(entry => entry.CustomerId <= 0 || entry.VisitCode <= 0 || entry.VisitOrder <= 0) ||
            request.Entries.Select(entry => entry.CustomerId).Distinct().Count() != request.Entries.Count ||
            request.Entries.Select(entry => entry.VisitCode).Distinct().Count() != request.Entries.Count ||
            request.Entries.Select(entry => entry.VisitOrder).Distinct().Count() != request.Entries.Count)
            return BadRequest(new { message = "A rota deve ter clientes, códigos e ordens positivos, sem repetição." });

        var sellerExists = await database.Users.AnyAsync(user => user.Id == request.SellerId && user.Role == "Seller" && user.Active, cancellationToken);
        if (!sellerExists) return BadRequest(new { message = "Vendedor inexistente ou inativo." });
        var customers = await database.Customers.Where(customer => customer.SellerId == request.SellerId && customer.Active &&
                (customer.RouteEffectiveAtUtc == null || customer.RouteEffectiveAtUtc <= request.EffectiveAtUtc))
            .Select(customer => customer.Id).ToListAsync(cancellationToken);
        if (!customers.Order().SequenceEqual(request.Entries.Select(entry => entry.CustomerId).Order()))
            return BadRequest(new { message = "A rota precisa incluir exatamente todos os clientes ativos da carteira." });
        if (await database.RoutePlans.AnyAsync(plan => plan.SellerId == request.SellerId && plan.EffectiveAtUtc == request.EffectiveAtUtc, cancellationToken))
            return Conflict(new { message = "Já existe uma alteração de rota para esse instante." });

        var plan = new RoutePlan
        {
            SellerId = request.SellerId,
            EffectiveAtUtc = request.EffectiveAtUtc,
            Items = request.Entries.Select(entry => new RoutePlanItem
            {
                CustomerId = entry.CustomerId,
                VisitCode = entry.VisitCode,
                VisitOrder = entry.VisitOrder
            }).ToList()
        };
        database.RoutePlans.Add(plan);
        await database.SaveChangesAsync(cancellationToken);
        var customerNames = await database.Customers.AsNoTracking().Where(customer => customers.Contains(customer.Id))
            .ToDictionaryAsync(customer => customer.Id, customer => customer.TradeName ?? customer.LegalName, cancellationToken);
        var result = new RoutePlanDto(plan.Id, plan.SellerId, plan.EffectiveAtUtc,
            plan.Items.OrderBy(item => item.VisitOrder).Select(item => new RouteVisitDto(item.CustomerId,
                customerNames[item.CustomerId], item.VisitCode, item.VisitOrder)).ToArray());
        return CreatedAtAction(nameof(GetPlans), new { sellerId = plan.SellerId }, result);
    }

    private static RouteVisitDto ToDto(RoutePlanItem item) =>
        new(item.CustomerId, item.Customer.TradeName ?? item.Customer.LegalName, item.VisitCode, item.VisitOrder);
}
