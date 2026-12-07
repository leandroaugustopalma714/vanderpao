using Distribuidora.Core.Contracts;
using Distribuidora.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Distribuidora.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class PaymentMethodsController(DistribuidoraApiClient api) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try { return View(await api.GetPaymentMethodsAsync(cancellationToken)); }
        catch (HttpRequestException) { TempData["Error"] = "Não foi possível carregar formas de pagamento."; return View(Array.Empty<PaymentMethodDto>()); }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name, CancellationToken cancellationToken)
    {
        try { await api.CreatePaymentMethodAsync(name, cancellationToken); TempData["Success"] = "Forma de pagamento cadastrada."; }
        catch (HttpRequestException) { TempData["Error"] = "Não foi possível cadastrar. Confira o nome e tente novamente."; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, bool active, CancellationToken cancellationToken)
    {
        try { await api.SetPaymentMethodActiveAsync(id, active, cancellationToken); TempData["Success"] = "Situação atualizada."; }
        catch (HttpRequestException) { TempData["Error"] = "Não foi possível alterar a forma de pagamento."; }
        return RedirectToAction(nameof(Index));
    }
}
