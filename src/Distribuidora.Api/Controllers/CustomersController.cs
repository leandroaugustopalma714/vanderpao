using Distribuidora.Api.Data;
using Distribuidora.Api.Entities;
using Distribuidora.Core.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace Distribuidora.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/customers")]
public sealed class CustomersController(DistribuidoraDbContext database) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CustomerDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CustomerDto>>> GetAll(CancellationToken cancellationToken)
    {
        var query = database.Customers.AsNoTracking();
        if (!User.IsInRole("Admin"))
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var sellerId)) return Forbid();
            query = query.Where(customer => customer.SellerId == sellerId);
        }
        var customers = await query.OrderBy(customer => customer.LegalName)
            .Select(customer => new CustomerDto(
                customer.Id,
                customer.LegalName,
                customer.TradeName,
                customer.TaxId,
                customer.Phone,
                customer.Email,
                customer.Street,
                customer.Number,
                customer.Neighborhood,
                customer.PostalCode,
                customer.City,
                customer.State,
                customer.SellerId,
                customer.VisitCode,
                customer.VisitOrder,
                customer.RouteEffectiveAtUtc,
                customer.Active))
            .ToListAsync(cancellationToken);

        return Ok(customers);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CustomerDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var query = database.Customers.AsNoTracking().Where(item => item.Id == id);
        if (!User.IsInRole("Admin"))
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var sellerId)) return Forbid();
            query = query.Where(item => item.SellerId == sellerId);
        }
        var customer = await query.FirstOrDefaultAsync(cancellationToken);

        if (customer is null)
        {
            return NotFound();
        }

        return new CustomerDto(customer.Id, customer.LegalName, customer.TradeName,
            customer.TaxId, customer.Phone, customer.Email, customer.Street, customer.Number,
            customer.Neighborhood, customer.PostalCode, customer.City, customer.State,
            customer.SellerId, customer.VisitCode, customer.VisitOrder, customer.RouteEffectiveAtUtc, customer.Active);
    }

    [HttpGet("{id:int}/history")]
    public async Task<ActionResult<CustomerHistoryDto>> GetHistory(int id, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Forbid();
        var customer = await database.Customers.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id &&
            (User.IsInRole("Admin") || item.SellerId == userId), cancellationToken);
        if (customer is null) return NotFound();
        var query = database.Orders.AsNoTracking().Where(order => order.CustomerId == id && order.Sale != null)
            .Include(order => order.Items).Include(order => order.Sale).ThenInclude(sale => sale!.Receivables)
            .AsQueryable();
        if (!User.IsInRole("Admin")) query = query.Where(order => order.OrderGeneral.SellerId == userId);
        var orders = await query.OrderByDescending(order => order.Sale!.ConfirmedAt).Take(20).ToListAsync(cancellationToken);
        return Ok(new CustomerHistoryDto(customer.Id, customer.TradeName ?? customer.LegalName,
            orders.Select(order => new MobileResultOrderDto(order.CustomerId,
                customer.TradeName ?? customer.LegalName, order.Status, order.ExpectedTotal, order.FinalTotal,
                order.Items.Select(item => new MobileResultItemDto(item.ProductNameSnapshot, item.QuantityRequested,
                    item.QuantityFulfilled, item.QuantityRequested - item.QuantityFulfilled)).ToArray(),
                order.Sale!.Receivables.OrderBy(item => item.Number).Select(item => new MobileResultReceivableDto(
                    item.Number, item.DueDate, item.BaseValue, item.Status, item.ReceivedDate, item.ReceivedValue)).ToArray())).ToArray()));
    }

    [HttpPost]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CustomerDto>> Create(
        SaveCustomerRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.LegalName))
        {
            return BadRequest(new { message = "A razão social ou nome do cliente é obrigatório." });
        }

        var sellerId = request.SellerId;
        var visitCode = request.VisitCode;
        var visitOrder = request.VisitOrder;
        DateTime? routeEffectiveAtUtc;
        if (!User.IsInRole("Admin"))
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out sellerId)) return Forbid();
            var existingRoute = await database.Customers.Where(customer => customer.SellerId == sellerId)
                .Select(customer => new { customer.VisitCode, customer.VisitOrder }).ToListAsync(cancellationToken);
            visitCode = existingRoute.Count == 0 ? 10 : existingRoute.Max(customer => customer.VisitCode) + 10;
            visitOrder = existingRoute.Count == 0 ? 10 : existingRoute.Max(customer => customer.VisitOrder) + 10;
            routeEffectiveAtUtc = DateTime.UtcNow.AddHours(24);
        }
        else routeEffectiveAtUtc = DateTime.UtcNow.AddHours(24);
        if (sellerId <= 0 || visitCode <= 0 || visitOrder <= 0 ||
            !await database.Users.AnyAsync(user => user.Id == sellerId && user.Role == "Seller" && user.Active, cancellationToken))
            return BadRequest(new { message = "Selecione vendedor ativo e informe código e ordem de visita positivos." });
        if (await database.Customers.AnyAsync(customer => customer.SellerId == sellerId &&
                (customer.VisitCode == visitCode || customer.VisitOrder == visitOrder), cancellationToken))
            return Conflict(new { message = "Código de visita ou ordem já usado na carteira desse vendedor." });

        var taxId = string.IsNullOrWhiteSpace(request.TaxId) ? null : request.TaxId.Trim();
        if (taxId is not null && await database.Customers.AnyAsync(customer => customer.TaxId == taxId, cancellationToken))
        {
            return Conflict(new { message = "Já existe um cliente com esse documento." });
        }

        var customer = new Customer
        {
            LegalName = request.LegalName.Trim(),
            TradeName = Clean(request.TradeName),
            TaxId = taxId,
            Phone = Clean(request.Phone),
            Email = Clean(request.Email),
            Street = Clean(request.Street),
            Number = Clean(request.Number),
            Neighborhood = Clean(request.Neighborhood),
            PostalCode = Clean(request.PostalCode),
            City = Clean(request.City),
            State = Clean(request.State)?.ToUpperInvariant(),
            SellerId = sellerId,
            VisitCode = visitCode,
            VisitOrder = visitOrder,
            RouteEffectiveAtUtc = routeEffectiveAtUtc,
            Active = true
        };

        database.Customers.Add(customer);
        await database.SaveChangesAsync(cancellationToken);

        var result = new CustomerDto(customer.Id, customer.LegalName, customer.TradeName,
            customer.TaxId, customer.Phone, customer.Email, customer.Street, customer.Number,
            customer.Neighborhood, customer.PostalCode, customer.City, customer.State,
            customer.SellerId, customer.VisitCode, customer.VisitOrder, customer.RouteEffectiveAtUtc, customer.Active);
        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, result);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<CustomerDto>> UpdateProfile(int id, UpdateCustomerProfileRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.LegalName)) return BadRequest(new { message = "Nome do cliente é obrigatório." });
        var customer = await database.Customers.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (customer is null) return NotFound();
        var taxId = Clean(request.TaxId);
        if (taxId is not null && await database.Customers.AnyAsync(item => item.Id != id && item.TaxId == taxId, cancellationToken))
            return Conflict(new { message = "Já existe outro cliente com esse documento." });
        customer.LegalName = request.LegalName.Trim();
        customer.TradeName = Clean(request.TradeName);
        customer.TaxId = taxId;
        customer.Phone = Clean(request.Phone);
        customer.Email = Clean(request.Email);
        customer.Street = Clean(request.Street);
        customer.Number = Clean(request.Number);
        customer.Neighborhood = Clean(request.Neighborhood);
        customer.PostalCode = Clean(request.PostalCode);
        customer.City = Clean(request.City);
        customer.State = Clean(request.State)?.ToUpperInvariant();
        await database.SaveChangesAsync(cancellationToken);
        return Ok(new CustomerDto(customer.Id, customer.LegalName, customer.TradeName, customer.TaxId,
            customer.Phone, customer.Email, customer.Street, customer.Number, customer.Neighborhood,
            customer.PostalCode, customer.City, customer.State, customer.SellerId, customer.VisitCode,
            customer.VisitOrder, customer.RouteEffectiveAtUtc, customer.Active));
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/active")]
    public async Task<IActionResult> SetActive(int id, [FromBody] SetCustomerActiveRequest request, CancellationToken cancellationToken)
    {
        var customer = await database.Customers.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (customer is null) return NotFound();
        customer.Active = request.Active;
        await database.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}/route")]
    public async Task<IActionResult> AssignToSeller(int id, AssignCustomerRouteRequest request, CancellationToken cancellationToken)
    {
        var customer = await database.Customers.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (customer is null) return NotFound();
        if (customer.SellerId is not null) return Conflict(new { message = "Cliente já atribuído; altere sua posição programando uma nova rota." });
        if (request.SellerId <= 0 || request.VisitCode <= 0 || request.VisitOrder <= 0 ||
            !await database.Users.AnyAsync(user => user.Id == request.SellerId && user.Role == "Seller" && user.Active, cancellationToken))
            return BadRequest(new { message = "Escolha vendedor ativo e código e ordem positivos." });
        if (await database.Customers.AnyAsync(item => item.SellerId == request.SellerId &&
                (item.VisitCode == request.VisitCode || item.VisitOrder == request.VisitOrder), cancellationToken))
            return Conflict(new { message = "Código ou ordem já usados nessa carteira." });
        customer.SellerId = request.SellerId;
        customer.VisitCode = request.VisitCode;
        customer.VisitOrder = request.VisitOrder;
        customer.RouteEffectiveAtUtc = DateTime.UtcNow.AddHours(24);
        await database.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed record SetCustomerActiveRequest(bool Active);
