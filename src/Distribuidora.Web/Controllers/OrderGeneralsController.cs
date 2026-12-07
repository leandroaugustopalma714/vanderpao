using Distribuidora.Core.Contracts;
using Distribuidora.Web.Models;
using Distribuidora.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Distribuidora.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class OrderGeneralsController(DistribuidoraApiClient api) : Controller
{
    public async Task<IActionResult> Index(string status = "", CancellationToken cancellationToken = default)
    {
        ViewBag.Status = status;
        try { return View(await api.GetOrderGeneralsAsync(status, cancellationToken)); }
        catch (HttpRequestException) { TempData["Error"] = "Não foi possível consultar os pedidos gerais."; return View(Array.Empty<OrderGeneralSummaryDto>()); }
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var cut = await api.GetCutPreviewAsync(id, cancellationToken);
            if (cut is null) return NotFound();
            return View(new ManageCutViewModel
            {
                Id = cut.OrderGeneralId,
                Status = cut.Status,
                Lines = cut.Lines.Select(line => new CutLineEditViewModel
                {
                    OrderItemId = line.OrderItemId, CustomerId = line.CustomerId, CustomerName = line.CustomerName,
                    ProductId = line.ProductId, ProductName = line.ProductName, QuantityRequested = line.QuantityRequested,
                    SuggestedQuantity = line.SuggestedQuantity, QuantityFulfilled = line.QuantityFulfilled,
                    ProductExpired = line.ProductExpired
                }).ToList()
            });
        }
        catch (HttpRequestException) { TempData["Error"] = "Não foi possível abrir o corte deste lote."; return RedirectToAction(nameof(Index)); }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCut(ManageCutViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View("Details", model);
        try
        {
            await api.SetCutAsync(model.Id, new SetCutRequest(model.Lines.Select(line =>
                new SetCutLineRequest(line.OrderItemId, line.QuantityFulfilled)).ToArray()), cancellationToken);
            TempData["Success"] = "Corte salvo. A API conferirá saldo e validade novamente na confirmação.";
            return RedirectToAction(nameof(Details), new { id = model.Id });
        }
        catch (HttpRequestException) { ModelState.AddModelError(string.Empty, "Corte inválido ou estoque insuficiente. Recarregue a prévia."); return View("Details", model); }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var result = await api.ConfirmOrderGeneralAsync(id, cancellationToken);
            TempData["Success"] = $"Lote confirmado · {result?.SalesCreated ?? 0} vendas · {result?.ReceivablesCreated ?? 0} parcelas.";
        }
        catch (HttpRequestException) { TempData["Error"] = "Confirmação recusada. O estoque ou validade pode ter mudado; recarregue e revise o corte."; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(Guid id, string reason, CancellationToken cancellationToken)
    {
        try { await api.CancelOrderGeneralAsync(id, reason, cancellationToken); TempData["Success"] = "Lote cancelado sem movimentação de estoque."; }
        catch (HttpRequestException) { TempData["Error"] = "Não foi possível cancelar o lote. Informe um motivo e confira se ainda está pendente."; }
        return RedirectToAction(nameof(Index));
    }
}
