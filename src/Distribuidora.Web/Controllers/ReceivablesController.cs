using Distribuidora.Web.Models;
using Distribuidora.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Distribuidora.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class ReceivablesController(DistribuidoraApiClient api) : Controller
{
    public async Task<IActionResult> Index(string status = "all", CancellationToken cancellationToken = default)
    {
        ViewBag.Status = status;
        try { return View(await api.GetReceivablesAsync(status, cancellationToken)); }
        catch (HttpRequestException) { TempData["Error"] = "Não foi possível consultar as contas a receber."; return View(Array.Empty<Distribuidora.Core.Contracts.ReceivableListDto>()); }
    }

    [HttpGet]
    public async Task<IActionResult> Preview(long id, DateOnly? receivedDate, CancellationToken cancellationToken)
    {
        var date = receivedDate ?? DateOnly.FromDateTime(DateTime.Today);
        try
        {
            var preview = await api.PreviewReceivableAsync(id, date, cancellationToken);
            if (preview is null) return NotFound();
            return View(new ReceiveReceivableViewModel { Id = id, ReceivedDate = date, Preview = preview });
        }
        catch (HttpRequestException) { TempData["Error"] = "Não foi possível calcular o recebimento. Confira se a parcela ainda está aberta."; return RedirectToAction(nameof(Index)); }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Receive(ReceiveReceivableViewModel model, CancellationToken cancellationToken)
    {
        try
        {
            var result = await api.ReceiveReceivableAsync(model.Id, model.ReceivedDate, cancellationToken);
            TempData["Success"] = result is null ? "Recebimento registrado." : $"Recebimento integral de {result.AmountReceived:C} registrado.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException)
        {
            TempData["Error"] = "Recebimento recusado. A parcela pode ter sido paga, ou a data informada não é válida.";
            return RedirectToAction(nameof(Preview), new { id = model.Id, receivedDate = model.ReceivedDate });
        }
    }
}
