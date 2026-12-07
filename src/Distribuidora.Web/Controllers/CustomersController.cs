using Distribuidora.Core.Contracts;
using Distribuidora.Web.Models;
using Distribuidora.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Distribuidora.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class CustomersController(DistribuidoraApiClient api) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try
        {
            ViewBag.Sellers = await api.GetSellersAsync(cancellationToken);
            return View(await api.GetCustomersAsync(cancellationToken));
        }
        catch (HttpRequestException)
        {
            TempData["Error"] = "Não foi possível consultar a API. Confira se ela está iniciada.";
            ViewBag.Sellers = Array.Empty<UserDto>();
            return View(Array.Empty<CustomerDto>());
        }
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new SaveCustomerViewModel();
        await LoadSellersAsync(cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var customer = await api.GetCustomerAsync(id, cancellationToken);
        if (customer is null) return NotFound();
        return View(new EditCustomerViewModel
        {
            Id = customer.Id,
            LegalName = customer.LegalName, TradeName = customer.TradeName, TaxId = customer.TaxId,
            Phone = customer.Phone, Email = customer.Email, Street = customer.Street, Number = customer.Number,
            Neighborhood = customer.Neighborhood, PostalCode = customer.PostalCode, City = customer.City, State = customer.State
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditCustomerViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            await api.UpdateCustomerProfileAsync(id, new UpdateCustomerProfileRequest(model.LegalName, model.TradeName,
                model.TaxId, model.Phone, model.Email, model.Street, model.Number, model.Neighborhood,
                model.PostalCode, model.City, model.State), cancellationToken);
            TempData["Success"] = "Cadastro do cliente atualizado.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException) { ModelState.AddModelError(string.Empty, "Não foi possível atualizar o cliente. Confira se o documento já está sendo usado."); return View(model); }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SaveCustomerViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) { await LoadSellersAsync(cancellationToken); return View(model); }

        try
        {
            await api.CreateCustomerAsync(new SaveCustomerRequest(
                model.LegalName, model.TradeName, model.TaxId, model.Phone, model.Email,
                model.Street, model.Number, model.Neighborhood, model.PostalCode, model.City, model.State,
                model.SellerId, model.VisitCode, model.VisitOrder), cancellationToken);
            TempData["Success"] = "Cliente cadastrado.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "A API não conseguiu cadastrar o cliente. Confira o documento e tente novamente.");
            await LoadSellersAsync(cancellationToken);
            return View(model);
        }
    }

    private async Task LoadSellersAsync(CancellationToken cancellationToken)
    {
        try { ViewBag.Sellers = await api.GetSellersAsync(cancellationToken); }
        catch (HttpRequestException) { ViewBag.Sellers = Array.Empty<UserDto>(); }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignToSeller(int id, int sellerId, int visitCode, int visitOrder, CancellationToken cancellationToken)
    {
        try
        {
            await api.AssignCustomerToSellerAsync(id, sellerId, visitCode, visitOrder, cancellationToken);
            TempData["Success"] = "Cliente atribuído. A inclusão na rota entrará em vigor após 24 horas.";
        }
        catch (HttpRequestException) { TempData["Error"] = "A API recusou a atribuição. Confira os dados da carteira."; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, bool active, CancellationToken cancellationToken)
    {
        try { await api.SetCustomerActiveAsync(id, active, cancellationToken); TempData["Success"] = active ? "Cliente ativado." : "Cliente desativado."; }
        catch (HttpRequestException) { TempData["Error"] = "Não foi possível atualizar o cliente."; }
        return RedirectToAction(nameof(Index));
    }
}
