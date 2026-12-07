using System.Net.Http.Headers;
using System.Security.Claims;

namespace Distribuidora.Web.Services;

public sealed class ApiAuthenticationHeaderHandler(IHttpContextAccessor contextAccessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = contextAccessor.HttpContext?.User.FindFirstValue("ApiAccessToken");
        if (!string.IsNullOrWhiteSpace(token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return base.SendAsync(request, cancellationToken);
    }
}
