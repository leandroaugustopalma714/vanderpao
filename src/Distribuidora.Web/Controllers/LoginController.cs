using System.Security.Claims;
using Distribuidora.Core.Contracts;
using Distribuidora.Web.Models;
using Distribuidora.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Distribuidora.Web.Controllers;

public sealed class LoginController(DistribuidoraApiClient api) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Index(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var result = await api.LoginAsync(new LoginRequest(model.Login, model.Password), cancellationToken);
            if (result.Role != "Admin")
            {
                ModelState.AddModelError(string.Empty, "Acesso ao painel permitido somente para administrador.");
                return View(model);
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, result.UserId.ToString()),
                new(ClaimTypes.Name, result.Name),
                new(ClaimTypes.Role, result.Role),
                new("ApiAccessToken", result.AccessToken)
            };
            await HttpContext.SignInAsync("VanderPaoCookie", new ClaimsPrincipal(new ClaimsIdentity(claims, "VanderPaoCookie")));
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)) return Redirect(model.ReturnUrl);
            return RedirectToAction("Index", "Home");
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "Não foi possível autenticar. Confira se a API está disponível e os dados corretos.");
            return View(model);
        }
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("VanderPaoCookie");
        return RedirectToAction(nameof(Index));
    }
}
