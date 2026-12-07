using Distribuidora.Core.Contracts;
using Distribuidora.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Distribuidora.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class CategoriesController(DistribuidoraApiClient api) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try { return View(await api.GetCategoriesAsync(cancellationToken)); }
        catch (HttpRequestException) { TempData["Error"] = "Não foi possível consultar categorias."; return View(Array.Empty<CategoryDto>()); }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int? id, string name, CancellationToken cancellationToken)
    {
        try { await api.SaveCategoryAsync(id, name, cancellationToken); TempData["Success"] = "Categoria salva."; }
        catch (HttpRequestException) { TempData["Error"] = "Nome inválido ou já cadastrado."; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, bool active, CancellationToken cancellationToken)
    {
        try { await api.SetCategoryActiveAsync(id, active, cancellationToken); TempData["Success"] = "Situação atualizada."; }
        catch (HttpRequestException) { TempData["Error"] = "Não foi possível atualizar a categoria."; }
        return RedirectToAction(nameof(Index));
    }
}
