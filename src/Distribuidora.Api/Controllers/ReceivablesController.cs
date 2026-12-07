using System.Data;
using Distribuidora.Api.Data;
using Distribuidora.Api.Services;
using Distribuidora.Core.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Distribuidora.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/receivables")]
public sealed class ReceivablesController(DistribuidoraDbContext database) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ReceivableListDto>>> GetAll(
        [FromQuery] string status = "all", [FromQuery] int? customerId = null, CancellationToken cancellationToken = default)
    {
        var query = database.Receivables.AsNoTracking()
            .Include(item => item.Sale).ThenInclude(sale => sale.Order).ThenInclude(order => order.Customer)
            .Include(item => item.PaymentMethod).AsQueryable();
        if (customerId is > 0) query = query.Where(item => item.Sale.Order.CustomerId == customerId);
        if (status == "open") query = query.Where(item => item.Status == "Open");
        else if (status == "paid") query = query.Where(item => item.Status == "Paid");
        else if (status == "overdue") query = query.Where(item => item.Status == "Open" && item.DueDate < DateOnly.FromDateTime(DateTime.UtcNow));
        else if (status != "all") return BadRequest(new { message = "Filtro de situação inválido." });
        var rows = await query.OrderBy(item => item.DueDate).ToListAsync(cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return Ok(rows.Select(item => new ReceivableListDto(item.Id, item.SaleId,
            item.Sale.Order.CustomerId, item.Sale.Order.Customer.TradeName ?? item.Sale.Order.Customer.LegalName,
            item.Number, item.DueDate, item.BaseValue,
            item.Status == "Open" && item.DueDate < today ? "Vencida" : item.Status,
            item.ReceivedDate, item.Fine, item.Interest, item.EarlyDiscount, item.ReceivedValue,
            item.PaymentMethod.Name)).ToArray());
    }

    [HttpGet("{id:long}/preview")]
    public async Task<ActionResult<ReceivablePaymentPreviewDto>> Preview(long id, [FromQuery] DateOnly? receivedDate,
        CancellationToken cancellationToken)
    {
        var receivable = await database.Receivables.Include(item => item.Sale)
            .AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (receivable is null) return NotFound();
        if (receivable.Status != "Open") return Conflict(new { message = "A parcela já foi recebida." });
        var date = receivedDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var saleDate = DateOnly.FromDateTime(receivable.Sale.ConfirmedAt);
        if (date < saleDate || date > DateOnly.FromDateTime(DateTime.UtcNow))
            return BadRequest(new { message = "A data de recebimento deve estar entre a confirmação da venda e hoje." });
        var calc = PaymentCalculator.CalculateReceipt(receivable.BaseValue, receivable.DueDate, date);
        return Ok(new ReceivablePaymentPreviewDto(id, receivable.BaseValue, receivable.DueDate, date,
            calc.DaysFromDue, calc.Fine, calc.Interest, calc.EarlyDiscount, calc.AmountReceived));
    }

    [HttpPost("{id:long}/receive")]
    public async Task<ActionResult<ReceivablePaymentPreviewDto>> Receive(long id, ReceiveReceivableRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var receivable = await database.Receivables.Include(item => item.Sale)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (receivable is null) return NotFound();
        if (receivable.Status != "Open") return Conflict(new { message = "A parcela já foi recebida." });
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.ReceivedDate < DateOnly.FromDateTime(receivable.Sale.ConfirmedAt) || request.ReceivedDate > today)
            return BadRequest(new { message = "A data de recebimento deve estar entre a confirmação da venda e hoje." });

        var calc = PaymentCalculator.CalculateReceipt(receivable.BaseValue, receivable.DueDate, request.ReceivedDate);
        receivable.Status = "Paid";
        receivable.ReceivedDate = request.ReceivedDate;
        receivable.Fine = calc.Fine;
        receivable.Interest = calc.Interest;
        receivable.EarlyDiscount = calc.EarlyDiscount;
        receivable.ReceivedValue = calc.AmountReceived;
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(new ReceivablePaymentPreviewDto(id, receivable.BaseValue, receivable.DueDate, request.ReceivedDate,
            calc.DaysFromDue, calc.Fine, calc.Interest, calc.EarlyDiscount, calc.AmountReceived));
    }
}
