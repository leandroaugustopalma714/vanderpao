using Distribuidora.Core.Contracts;
using Distribuidora.Web.Models;
using Distribuidora.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Distribuidora.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class RoutesController(DistribuidoraApiClient api) : Controller
{
    public async Task<IActionResult> Index(int sellerId = 0, CancellationToken cancellationToken = default)
    {
        var model = new ManageRouteViewModel { SellerId = sellerId };
        await LoadAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Schedule(ManageRouteViewModel model, CancellationToken cancellationToken)
    {
        if (model.Entries.Select(entry => entry.CustomerId).Distinct().Count() != model.Entries.Count ||
            model.Entries.Select(entry => entry.VisitCode).Distinct().Count() != model.Entries.Count ||
            model.Entries.Select(entry => entry.VisitOrder).Distinct().Count() != model.Entries.Count)
            ModelState.AddModelError(string.Empty, "Clientes, códigos e ordens precisam ser únicos.");

        if (!ModelState.IsValid)
        {
            await LoadAsync(model, cancellationToken, preserveEntries: true);
            return View("Index", model);
        }

        try
        {
            var effectiveUtc = DateTime.SpecifyKind(model.EffectiveAtLocal, DateTimeKind.Local).ToUniversalTime();
            await api.ScheduleRouteAsync(new ScheduleRouteRequest(model.SellerId, effectiveUtc,
                model.Entries.Select(entry => new RouteEntryRequest(entry.CustomerId, entry.VisitCode, entry.VisitOrder)).ToArray()), cancellationToken);
            TempData["Success"] = "A nova sequência foi programada e entrará em vigor no horário indicado. Ciclos iniciados mantêm a rota original.";
            return RedirectToAction(nameof(Index), new { sellerId = model.SellerId });
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "A API recusou a alteração. Confira vendedor, clientes e o prazo mínimo de 24 horas.");
            await LoadAsync(model, cancellationToken, preserveEntries: true);
            return View("Index", model);
        }
    }

    private async Task LoadAsync(ManageRouteViewModel model, CancellationToken cancellationToken, bool preserveEntries = false)
    {
        try
        {
            model.Sellers = await api.GetSellersAsync(cancellationToken);
            if (model.SellerId <= 0 || !model.Sellers.Any(seller => seller.Id == model.SellerId)) return;
            var route = await api.GetActiveRouteAsync(model.SellerId, cancellationToken);
            model.CurrentVisits = route?.Visits ?? [];
            model.Plans = await api.GetRoutePlansAsync(model.SellerId, cancellationToken);
            if (!preserveEntries || model.Entries.Count == 0)
                model.Entries = model.CurrentVisits.Select(visit => new RouteEntryEditViewModel
                {
                    CustomerId = visit.CustomerId,
                    CustomerName = visit.CustomerName,
                    VisitCode = visit.VisitCode,
                    VisitOrder = visit.VisitOrder
                }).ToList();
        }
        catch (HttpRequestException) { TempData["Error"] = "Não foi possível carregar a carteira e os roteiros."; }
    }
}
