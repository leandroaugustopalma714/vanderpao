using Distribuidora.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Distribuidora.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class SalesController(DistribuidoraApiClient api) : Controller
{
    public async Task<IActionResult> Index(int? customerId, int? sellerId, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        ViewBag.CustomerId = customerId;
        ViewBag.SellerId = sellerId;
        ViewBag.From = from?.ToString("yyyy-MM-dd");
        ViewBag.To = to?.ToString("yyyy-MM-dd");
        try
        {
            ViewBag.Sellers = await api.GetSellersAsync(cancellationToken);
            return View(await api.GetSalesAsync(customerId, sellerId, from, to, cancellationToken));
        }
        catch (HttpRequestException)
        {
            TempData["Error"] = "Não foi possível consultar vendas.";
            ViewBag.Sellers = Array.Empty<Distribuidora.Core.Contracts.UserDto>();
            return View(Array.Empty<Distribuidora.Core.Contracts.SaleListDto>());
        }
    }
}
