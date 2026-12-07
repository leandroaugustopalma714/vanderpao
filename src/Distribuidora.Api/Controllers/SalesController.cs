using Distribuidora.Api.Data;
using Distribuidora.Core.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Distribuidora.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/sales")]
public sealed class SalesController(DistribuidoraDbContext database) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SaleListDto>>> GetAll([FromQuery] int? customerId,
        [FromQuery] int? sellerId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        CancellationToken cancellationToken)
    {
        var query = database.Sales.AsNoTracking().Include(sale => sale.Order).ThenInclude(order => order.Customer)
            .Include(sale => sale.Order).ThenInclude(order => order.OrderGeneral)
            .Include(sale => sale.Items).Include(sale => sale.Receivables).AsQueryable();
        if (customerId is > 0) query = query.Where(sale => sale.Order.CustomerId == customerId);
        if (sellerId is > 0) query = query.Where(sale => sale.Order.OrderGeneral.SellerId == sellerId);
        if (from is not null) query = query.Where(sale => sale.ConfirmedAt >= from.Value.ToDateTime(TimeOnly.MinValue));
        if (to is not null) query = query.Where(sale => sale.ConfirmedAt < to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));
        var sales = await query.OrderByDescending(sale => sale.ConfirmedAt).ToListAsync(cancellationToken);
        return Ok(sales.Select(sale => new SaleListDto(sale.Id, sale.Order.CustomerId,
            sale.Order.Customer.TradeName ?? sale.Order.Customer.LegalName, sale.Order.OrderGeneral.SellerId,
            sale.ConfirmedAt, sale.FinalTotal, sale.Items.Count, sale.Receivables.Count)).ToArray());
    }
}
