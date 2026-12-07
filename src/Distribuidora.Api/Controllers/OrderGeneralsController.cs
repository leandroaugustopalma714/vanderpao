using System.Data;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Distribuidora.Api.Data;
using Distribuidora.Api.Entities;
using Distribuidora.Api.Services;
using Distribuidora.Core.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Distribuidora.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/order-generals")]
public sealed class OrderGeneralsController(DistribuidoraDbContext database) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Seller")]
    public async Task<ActionResult<OrderGeneralSummaryDto>> Submit(SubmitOrderGeneralRequest request, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var sellerId)) return Forbid();
        if (request.SendId == Guid.Empty || request.RouteStartedAtUtc.Kind != DateTimeKind.Utc || request.RouteStartedAtUtc > DateTime.UtcNow ||
            request.Visits is null || request.Orders is null || request.Visits.Any(visit => visit is null) ||
            request.Orders.Any(order => order is null || order.Items is null || order.Installments is null))
            return BadRequest(new { message = "Envio, instante UTC de início, visitas e pedidos são obrigatórios." });

        var payloadHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(request))));
        var existing = await database.OrderGenerals.AsNoTracking().FirstOrDefaultAsync(batch => batch.SendId == request.SendId, cancellationToken);
        if (existing is not null)
        {
            if (existing.PayloadHash != payloadHash) return Conflict(new { message = "Identificador de envio já utilizado para outro conteúdo." });
            return Ok(await SummaryAsync(existing, cancellationToken));
        }

        var route = await ResolveRouteAsync(sellerId, request.RouteStartedAtUtc, cancellationToken);
        if (route.Count == 0 || request.Visits.Count != route.Count)
            return BadRequest(new { message = "A rota enviada não corresponde à carteira do ciclo." });
        if (request.Visits.Select(visit => visit.CustomerId).Distinct().Count() != request.Visits.Count)
            return BadRequest(new { message = "Cada cliente só pode aparecer uma vez na rota enviada." });
        var visitsByCustomer = request.Visits.ToDictionary(visit => visit.CustomerId);
        if (visitsByCustomer.Count != route.Count || route.Any(entry =>
                !visitsByCustomer.TryGetValue(entry.CustomerId, out var visit) || visit.VisitOrderSnapshot != entry.VisitOrder ||
                visit.Status is not ("PedidoRegistrado" or "Pulado")))
            return BadRequest(new { message = "Cada visita deve estar concluída na ordem da rota e corresponder ao roteiro sincronizado." });

        foreach (var visit in request.Visits)
        {
            if (visit.Status == "Pulado" && (visit.SkipReason is not ("Não fará pedido" or "Local fechado" or "Indisponível" or "Outro") ||
                visit.SkipReason == "Outro" && string.IsNullOrWhiteSpace(visit.Note)))
                return BadRequest(new { message = "Cada visita pulada exige um motivo válido; 'Outro' também exige observação." });
            if (visit.Status == "PedidoRegistrado" && string.IsNullOrWhiteSpace(visit.SkipReason) == false)
                return BadRequest(new { message = "Uma visita com pedido não pode conter motivo de pulo." });
        }
        if (request.Orders.Count == 0)
            return BadRequest(new { message = "Lotes sem pedidos não podem ser enviados." });
        if (request.Orders.Select(order => order.CustomerId).Distinct().Count() != request.Orders.Count ||
            request.Orders.Any(order => !visitsByCustomer.TryGetValue(order.CustomerId, out var visit) || visit.Status != "PedidoRegistrado") ||
            request.Visits.Count(visit => visit.Status == "PedidoRegistrado") != request.Orders.Count)
            return BadRequest(new { message = "Cada visita com pedido precisa ter exatamente um pedido, e as visitas puladas não podem ter pedido." });

        var paymentMethods = await database.PaymentMethods.AsNoTracking().Where(method => method.Active)
            .ToDictionaryAsync(method => method.Id, cancellationToken);
        var productIds = request.Orders.SelectMany(order => order.Items).Select(item => item.ProductId).Distinct().ToArray();
        var products = await database.Products.Where(product => productIds.Contains(product.Id)).ToDictionaryAsync(product => product.Id, cancellationToken);
        foreach (var submittedOrder in request.Orders)
        {
            if (submittedOrder.Items is null || submittedOrder.Items.Count == 0 ||
                submittedOrder.Items.Any(item => item.Quantity <= 0 || item.ProductId <= 0) ||
                submittedOrder.Items.Select(item => item.ProductId).Distinct().Count() != submittedOrder.Items.Count)
                return BadRequest(new { message = $"Pedido do cliente {submittedOrder.CustomerId}: itens vazios, repetidos ou com quantidade inválida." });
            if (submittedOrder.PaymentCondition is not ("À vista" or "7/14" or "7/14/21"))
                return BadRequest(new { message = $"Pedido do cliente {submittedOrder.CustomerId}: condição de pagamento inválida." });
            var expectedInstallments = submittedOrder.PaymentCondition == "À vista" ? 1 : submittedOrder.PaymentCondition == "7/14" ? 2 : 3;
            if (submittedOrder.Installments is null || submittedOrder.Installments.Count != expectedInstallments ||
                submittedOrder.Installments.Any(installment => !paymentMethods.ContainsKey(installment.PaymentMethodId)))
                return BadRequest(new { message = $"Pedido do cliente {submittedOrder.CustomerId}: selecione uma forma ativa para cada parcela." });
            foreach (var item in submittedOrder.Items)
            {
                if (!products.TryGetValue(item.ProductId, out var product) || !product.Active)
                    return BadRequest(new { message = $"Produto {item.ProductId} indisponível no pedido do cliente {submittedOrder.CustomerId}." });
                if (item.UnitPrice != product.Price)
                    return Conflict(new { message = $"Divergência de preço para {product.Name} no cliente {submittedOrder.CustomerId}; atualize o catálogo e revise o pedido." });
            }
        }

        var batch = new OrderGeneral
        {
            SendId = request.SendId,
            PayloadHash = payloadHash,
            SellerId = sellerId,
            CreatedAt = request.RouteStartedAtUtc,
            SentAt = DateTime.UtcNow,
            Status = "Received"
        };
        foreach (var submittedVisit in request.Visits)
        {
            var visit = new Visit
            {
                CustomerId = submittedVisit.CustomerId,
                VisitOrderSnapshot = submittedVisit.VisitOrderSnapshot,
                Status = submittedVisit.Status,
                SkipReason = submittedVisit.SkipReason,
                Note = submittedVisit.Note?.Trim()
            };
            batch.Visits.Add(visit);
            var submittedOrder = request.Orders.FirstOrDefault(order => order.CustomerId == visit.CustomerId);
            if (submittedOrder is null) continue;
            var total = decimal.Round(submittedOrder.Items.Sum(item => item.Quantity * item.UnitPrice), 2, MidpointRounding.AwayFromZero);
            var methodIds = submittedOrder.Installments.Select(installment => installment.PaymentMethodId).ToArray();
            var preview = PaymentCalculator.CreatePlan(total, submittedOrder.PaymentCondition, methodIds, DateOnly.FromDateTime(DateTime.UtcNow));
            var order = new CustomerOrder
            {
                CustomerId = visit.CustomerId,
                Visit = visit,
                PaymentCondition = submittedOrder.PaymentCondition,
                Status = "Received",
                ExpectedTotal = total
            };
            foreach (var item in submittedOrder.Items)
            {
                var product = products[item.ProductId];
                order.Items.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductNameSnapshot = product.Name,
                    UnitPriceSnapshot = product.Price,
                    QuantityRequested = item.Quantity
                });
            }
            foreach (var installment in preview)
                order.Installments.Add(new OrderInstallment
                {
                    Number = installment.Number,
                    DueInDays = installment.DaysUntilDue,
                    PaymentMethodId = installment.PaymentMethodId,
                    ExpectedValue = installment.BaseValue
                });
            batch.Orders.Add(order);
        }
        database.OrderGenerals.Add(batch);
        try { await database.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException)
        {
            var duplicate = await database.OrderGenerals.AsNoTracking().FirstOrDefaultAsync(item => item.SendId == request.SendId, cancellationToken);
            if (duplicate is not null && duplicate.PayloadHash == payloadHash) return Ok(await SummaryAsync(duplicate, cancellationToken));
            return Conflict(new { message = "Envio duplicado ou conflito de integridade; consulte o estado do identificador antes de reenviar." });
        }
        return CreatedAtAction(nameof(GetById), new { id = batch.Id }, await SummaryAsync(batch, cancellationToken));
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IReadOnlyList<OrderGeneralSummaryDto>>> GetAll([FromQuery] string? status, CancellationToken cancellationToken)
    {
        var query = database.OrderGenerals.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(batch => batch.Status == status);
        var batches = await query.OrderByDescending(batch => batch.SentAt).ToListAsync(cancellationToken);
        var result = new List<OrderGeneralSummaryDto>(batches.Count);
        foreach (var batch in batches) result.Add(await SummaryAsync(batch, cancellationToken));
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderGeneralSummaryDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Forbid();
        var query = database.OrderGenerals.AsNoTracking().Where(batch => batch.Id == id);
        if (!User.IsInRole("Admin")) query = query.Where(batch => batch.SellerId == userId);
        var batch = await query.FirstOrDefaultAsync(cancellationToken);
        return batch is null ? NotFound() : Ok(await SummaryAsync(batch, cancellationToken));
    }

    [HttpGet("by-send/{sendId:guid}")]
    [Authorize(Roles = "Seller")]
    public async Task<ActionResult<OrderGeneralSummaryDto>> GetBySendId(Guid sendId, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var sellerId)) return Forbid();
        var batch = await database.OrderGenerals.AsNoTracking()
            .FirstOrDefaultAsync(item => item.SendId == sendId && item.SellerId == sellerId, cancellationToken);
        return batch is null ? NotFound() : Ok(await SummaryAsync(batch, cancellationToken));
    }

    [HttpGet("{id:guid}/result")]
    public async Task<ActionResult<MobileOrderGeneralResultDto>> GetResult(Guid id, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Forbid();
        var query = database.OrderGenerals.AsNoTracking().Where(batch => batch.Id == id);
        if (!User.IsInRole("Admin")) query = query.Where(batch => batch.SellerId == userId);
        var batch = await query.Include(item => item.Orders).ThenInclude(order => order.Customer)
            .Include(item => item.Orders).ThenInclude(order => order.Items)
            .Include(item => item.Orders).ThenInclude(order => order.Sale).ThenInclude(sale => sale!.Receivables)
            .FirstOrDefaultAsync(cancellationToken);
        if (batch is null) return NotFound();
        return Ok(new MobileOrderGeneralResultDto(batch.Id, batch.Status, batch.CancellationReason,
            batch.Orders.Select(order => new MobileResultOrderDto(order.CustomerId,
                order.Customer.TradeName ?? order.Customer.LegalName, order.Status, order.ExpectedTotal, order.FinalTotal,
                order.Items.Select(item => new MobileResultItemDto(item.ProductNameSnapshot, item.QuantityRequested,
                    item.QuantityFulfilled, item.QuantityRequested - item.QuantityFulfilled)).ToArray(),
                order.Sale?.Receivables.OrderBy(item => item.Number).Select(item => new MobileResultReceivableDto(
                    item.Number, item.DueDate, item.BaseValue, item.Status, item.ReceivedDate, item.ReceivedValue)).ToArray() ?? []))
                .ToArray()));
    }

    [HttpGet("{id:guid}/cut-preview")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<CutPreviewDto>> PreviewCut(Guid id, CancellationToken cancellationToken)
    {
        var batch = await LoadBatchAsync(id, cancellationToken);
        if (batch is null) return NotFound();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var visitOrder = batch.Visits.ToDictionary(visit => visit.CustomerId, visit => visit.VisitOrderSnapshot);
        var suggested = new Dictionary<long, int>();
        foreach (var group in batch.Orders.SelectMany(order => order.Items.Select(item => new { order.CustomerId, Item = item }))
                     .GroupBy(row => row.Item.ProductId))
        {
            var product = group.First().Item.Product;
            var stock = product.ExpirationDate < today || !product.Active ? 0 : product.AvailableStock;
            var requests = group.Select(row => new RequestedQuantity(row.CustomerId, visitOrder[row.CustomerId], row.Item.QuantityRequested)).ToArray();
            var productSuggestion = InventoryCutCalculator.Suggest(stock, requests);
            foreach (var row in group) suggested[row.Item.Id] = productSuggestion[row.CustomerId];
        }
        return Ok(new CutPreviewDto(id, batch.Status, batch.Orders.SelectMany(order => order.Items.Select(item =>
        {
            var suggestion = suggested[item.Id];
            return new CutLineDto(item.Id, order.CustomerId, order.Customer.TradeName ?? order.Customer.LegalName,
                item.ProductId, item.ProductNameSnapshot, item.QuantityRequested, suggestion, item.QuantityFulfilled,
                item.Product.ExpirationDate < today);
        })).ToArray()));
    }

    [HttpPut("{id:guid}/cut")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SetCut(Guid id, SetCutRequest request, CancellationToken cancellationToken)
    {
        var batch = await LoadBatchAsync(id, cancellationToken);
        if (batch is null) return NotFound();
        if (batch.Status != "Received") return Conflict(new { message = "Somente lotes recebidos podem ter cortes ajustados." });
        var items = batch.Orders.SelectMany(order => order.Items).ToDictionary(item => item.Id);
        if (request.Lines is null || request.Lines.Count != items.Count || request.Lines.Select(line => line.OrderItemId).Distinct().Count() != items.Count)
            return BadRequest(new { message = "Informe exatamente uma quantidade atendida para cada item do lote." });
        foreach (var line in request.Lines)
        {
            if (!items.TryGetValue(line.OrderItemId, out var item) || line.QuantityFulfilled < 0 || line.QuantityFulfilled > item.QuantityRequested)
                return BadRequest(new { message = "Quantidade atendida precisa ficar entre zero e a quantidade solicitada." });
            item.QuantityFulfilled = line.QuantityFulfilled;
        }
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        foreach (var group in batch.Orders.SelectMany(order => order.Items).GroupBy(item => item.ProductId))
        {
            var product = group.First().Product;
            if (group.Sum(item => item.QuantityFulfilled) > (product.ExpirationDate < today || !product.Active ? 0 : product.AvailableStock))
                return BadRequest(new { message = $"O corte de {product.Name} excede o estoque válido disponível." });
        }
        batch.CutReviewed = true;
        await database.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/confirm")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<OrderConfirmationDto>> Confirm(Guid id, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var batch = await LoadBatchAsync(id, cancellationToken);
        if (batch is null) return NotFound();
        if (batch.Status == "Confirmed")
            return Ok(new OrderConfirmationDto(id, batch.Status, batch.Orders.Count(order => order.Sale is not null),
                batch.Orders.Sum(order => order.Sale?.Receivables.Count ?? 0)));
        if (batch.Status != "Received") return Conflict(new { message = "Somente lotes recebidos podem ser confirmados." });
        if (!batch.CutReviewed) return Conflict(new { message = "Revise e salve o corte antes de confirmar." });

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        foreach (var group in batch.Orders.SelectMany(order => order.Items).GroupBy(item => item.ProductId))
        {
            var product = group.First().Product;
            var totalFulfilled = group.Sum(item => item.QuantityFulfilled);
            if (group.Any(item => item.QuantityFulfilled < 0 || item.QuantityFulfilled > item.QuantityRequested) ||
                (totalFulfilled > 0 && (product.ExpirationDate < today || !product.Active)) || totalFulfilled > product.AvailableStock)
            {
                batch.CutReviewed = false;
                await database.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return Conflict(new { message = $"Estoque ou validade de {product.Name} mudou. Revise o corte antes de confirmar." });
            }
        }

        var methods = await database.PaymentMethods.AsNoTracking().Where(method => method.Active)
            .Select(method => method.Id).ToHashSetAsync(cancellationToken);
        var salesCreated = 0;
        var receivablesCreated = 0;
        foreach (var order in batch.Orders)
        {
            var attendedItems = order.Items.Where(item => item.QuantityFulfilled > 0).ToArray();
            if (attendedItems.Length == 0)
            {
                order.Status = "NaoAtendido";
                order.FinalTotal = 0m;
                continue;
            }
            if (order.Installments.Any(item => !methods.Contains(item.PaymentMethodId)))
                return Conflict(new { message = "Uma forma de pagamento foi desativada. Revise o lote." });

            var total = decimal.Round(attendedItems.Sum(item => item.QuantityFulfilled * item.UnitPriceSnapshot), 2, MidpointRounding.AwayFromZero);
            var sale = new Sale { ConfirmedAt = DateTime.UtcNow, FinalTotal = total };
            foreach (var item in attendedItems)
            {
                item.Product.AvailableStock -= item.QuantityFulfilled;
                sale.Items.Add(new SaleItem { ProductId = item.ProductId, Quantity = item.QuantityFulfilled, UnitPrice = item.UnitPriceSnapshot });
            }
            var plan = PaymentCalculator.CreatePlan(total, order.PaymentCondition,
                order.Installments.OrderBy(item => item.Number).Select(item => item.PaymentMethodId).ToArray(), today);
            foreach (var installment in plan)
            {
                var sourceInstallment = order.Installments.Single(item => item.Number == installment.Number);
                sourceInstallment.ExpectedValue = installment.BaseValue;
                sale.Receivables.Add(new Receivable
                {
                    Number = installment.Number,
                    PaymentMethodId = installment.PaymentMethodId,
                    DueDate = installment.DueDate,
                    BaseValue = installment.BaseValue,
                    Status = "Open",
                    OrderInstallment = sourceInstallment
                });
            }
            order.Sale = sale;
            order.FinalTotal = total;
            order.Status = attendedItems.Length == order.Items.Count && attendedItems.All(item => item.QuantityFulfilled == item.QuantityRequested)
                ? "AtendidoTotal" : "AtendidoParcial";
            salesCreated++;
            receivablesCreated += plan.Count;
        }
        batch.Status = "Confirmed";
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Conflict(new { message = "O estoque mudou durante a confirmação. Recarregue o lote e revise o corte." });
        }
        return Ok(new OrderConfirmationDto(id, batch.Status, salesCreated, receivablesCreated));
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Cancel(Guid id, CancelOrderGeneralRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Reason)) return BadRequest(new { message = "Informe o motivo do cancelamento." });
        var batch = await database.OrderGenerals.Include(item => item.Orders).ThenInclude(order => order.Items)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (batch is null) return NotFound();
        if (batch.Status != "Received") return Conflict(new { message = "Somente lotes recebidos podem ser cancelados." });
        batch.Status = "Cancelled";
        batch.CancellationReason = request.Reason.Trim();
        foreach (var order in batch.Orders) order.Status = "Cancelled";
        await database.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<List<RouteVisitDto>> ResolveRouteAsync(int sellerId, DateTime startedAtUtc, CancellationToken cancellationToken)
    {
        var plan = await database.RoutePlans.Include(item => item.Items).ThenInclude(item => item.Customer)
            .Where(item => item.SellerId == sellerId && item.EffectiveAtUtc <= startedAtUtc)
            .OrderByDescending(item => item.EffectiveAtUtc).FirstOrDefaultAsync(cancellationToken);
        if (plan is not null) return plan.Items.OrderBy(item => item.VisitOrder).Select(item =>
            new RouteVisitDto(item.CustomerId, item.Customer.TradeName ?? item.Customer.LegalName, item.VisitCode, item.VisitOrder)).ToList();
        return await database.Customers.AsNoTracking().Where(customer => customer.SellerId == sellerId && customer.Active &&
                (customer.RouteEffectiveAtUtc == null || customer.RouteEffectiveAtUtc <= startedAtUtc))
            .OrderBy(customer => customer.VisitOrder)
            .Select(customer => new RouteVisitDto(customer.Id, customer.TradeName ?? customer.LegalName,
                customer.VisitCode, customer.VisitOrder)).ToListAsync(cancellationToken);
    }

    private Task<OrderGeneral?> LoadBatchAsync(Guid id, CancellationToken cancellationToken) =>
        database.OrderGenerals.Include(batch => batch.Visits)
            .Include(batch => batch.Orders).ThenInclude(order => order.Customer)
            .Include(batch => batch.Orders).ThenInclude(order => order.Items).ThenInclude(item => item.Product)
            .Include(batch => batch.Orders).ThenInclude(order => order.Installments)
            .Include(batch => batch.Orders).ThenInclude(order => order.Sale).ThenInclude(sale => sale!.Receivables)
            .FirstOrDefaultAsync(batch => batch.Id == id, cancellationToken);

    private async Task<OrderGeneralSummaryDto> SummaryAsync(OrderGeneral batch, CancellationToken cancellationToken)
    {
        var orders = await database.Orders.AsNoTracking().CountAsync(order => order.OrderGeneralId == batch.Id, cancellationToken);
        var skipped = await database.Visits.AsNoTracking().CountAsync(visit => visit.OrderGeneralId == batch.Id && visit.Status == "Pulado", cancellationToken);
        return new OrderGeneralSummaryDto(batch.Id, batch.SendId, batch.SellerId, batch.Status, batch.SentAt ?? batch.CreatedAt, orders, skipped);
    }
}
