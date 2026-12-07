using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Text.Encodings.Web;
using System.Security.Claims;
using Distribuidora.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Distribuidora.Api.Services;

public sealed class ApiTokenAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    AccessTokenService tokens,
    DistribuidoraDbContext database)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var header) ||
            !AuthenticationHeaderValue.TryParse(header, out var authorization) ||
            !string.Equals(authorization.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(authorization.Parameter))
            return AuthenticateResult.NoResult();

        var principal = tokens.Validate(authorization.Parameter);
        if (principal is null) return AuthenticateResult.Fail("Token inválido ou expirado.");
        if (!int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return AuthenticateResult.Fail("Token inválido.");
        var role = principal.FindFirstValue(ClaimTypes.Role);
        var stillActive = database.Users.AsNoTracking().AnyAsync(user => user.Id == userId && user.Active && user.Role == role, Context.RequestAborted);
        if (!await stillActive) return AuthenticateResult.Fail("Conta inativa.");
        var ticket = new AuthenticationTicket(principal, AccessTokenService.Scheme);
        return AuthenticateResult.Success(ticket);
    }
}
