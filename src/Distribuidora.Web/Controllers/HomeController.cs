using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Distribuidora.Web.Models;
using Distribuidora.Web.Services;

namespace Distribuidora.Web.Controllers;

[Authorize(Roles = "Admin")]
public class HomeController(DistribuidoraApiClient api) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new DashboardViewModel();
        try
        {
            var productsTask = api.GetProductsAsync(cancellationToken: cancellationToken);
            var customersTask = api.GetCustomersAsync(cancellationToken);
            await Task.WhenAll(productsTask, customersTask);
            model.Products = await productsTask;
            model.ProductCount = model.Products.Count;
            model.CustomerCount = (await customersTask).Count;
            model.LowStockCount = model.Products.Count(product => product.AvailableStock <= 5);
            model.ApiAvailable = true;
        }
        catch (HttpRequestException)
        {
            model.Message = "Não foi possível conectar à API. Inicie a API e o MySQL para carregar os dados.";
        }
        catch (TaskCanceledException)
        {
            model.Message = "A API demorou para responder. Tente novamente.";
        }
        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
