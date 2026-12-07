using Distribuidora.Core.Contracts;
using Distribuidora.Web.Models;
using Distribuidora.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Distribuidora.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class ProductsController(DistribuidoraApiClient api) : Controller
{
    public async Task<IActionResult> Index(string validity = "all", int days = 15, CancellationToken cancellationToken = default)
    {
        ViewBag.Validity = validity;
        ViewBag.Days = days;
        try
        {
            return View(await api.GetProductsAsync(validity, days, cancellationToken));
        }
        catch (HttpRequestException)
        {
            TempData["Error"] = "Não foi possível consultar a API. Confira se ela está iniciada.";
            return View(Array.Empty<ProductDto>());
        }
    }

    [HttpGet]
    public IActionResult Create() => View(new SaveProductViewModel());

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        try
        {
            var product = await api.GetProductAsync(id, cancellationToken);
            if (product is null) return NotFound();
            return View(new SaveProductViewModel
            {
                Code = product.Code, Name = product.Name, GroupName = product.GroupName,
                Description = product.Description,
                Unit = product.Unit, Price = product.Price, AvailableStock = product.AvailableStock,
                ExpirationDate = product.ExpirationDate
            });
        }
        catch (HttpRequestException) { TempData["Error"] = "API indisponível."; return RedirectToAction(nameof(Index)); }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SaveProductViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            await api.CreateProductAsync(new SaveProductRequest(
                model.Code, model.Name, model.Description, model.GroupName,
                model.Unit, model.Price, model.AvailableStock, model.ExpirationDate), cancellationToken);
            TempData["Success"] = "Produto cadastrado.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "A API não conseguiu cadastrar o produto. Confira o código e tente novamente.");
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SaveProductViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            await api.UpdateProductAsync(id, new SaveProductRequest(model.Code, model.Name, model.Description,
                model.GroupName, model.Unit, model.Price, model.AvailableStock, model.ExpirationDate), cancellationToken);
            TempData["Success"] = "Produto atualizado.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException) { ModelState.AddModelError(string.Empty, "Não foi possível atualizar. Verifique o código e tente novamente."); return View(model); }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, bool active, CancellationToken cancellationToken)
    {
        try { await api.SetProductActiveAsync(id, active, cancellationToken); TempData["Success"] = active ? "Produto ativado." : "Produto desativado."; }
        catch (HttpRequestException) { TempData["Error"] = "Não foi possível alterar a situação do produto."; }
        return RedirectToAction(nameof(Index));
    }
}
