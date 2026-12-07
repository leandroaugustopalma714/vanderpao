using Distribuidora.Core.Contracts;
using Distribuidora.Web.Models;
using Distribuidora.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Distribuidora.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class UsersController(DistribuidoraApiClient api) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try { return View(await api.GetSellersAsync(cancellationToken)); }
        catch (HttpRequestException) { TempData["Error"] = "Não foi possível consultar os vendedores."; return View(Array.Empty<UserDto>()); }
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateSellerViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateSellerViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            await api.CreateSellerAsync(new CreateSellerRequest(model.Name, model.Login, model.Password), cancellationToken);
            TempData["Success"] = "Vendedor cadastrado. A senha é armazenada com hash seguro.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "A API rejeitou o cadastro. Confira se o login já existe e a senha tem 12 caracteres.");
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, bool active, CancellationToken cancellationToken)
    {
        try { await api.SetSellerActiveAsync(id, active, cancellationToken); TempData["Success"] = "Situação atualizada."; }
        catch (HttpRequestException) { TempData["Error"] = "Não foi possível atualizar o vendedor."; }
        return RedirectToAction(nameof(Index));
    }
}
