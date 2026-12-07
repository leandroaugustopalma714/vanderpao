using System.Net.Http.Headers;
using System.Net.Http.Json;
using Distribuidora.Core.Contracts;

namespace Distribuidora.Mobile.Services;

public sealed class ApiAuthService(HttpClient httpClient, ApiSession session)
{
    public async Task<bool> RestoreAndValidateAsync(CancellationToken cancellationToken = default)
    {
        await session.RestoreAsync();
        if (string.IsNullOrWhiteSpace(session.AccessToken)) return false;
        ConfigureClient();
        using var response = await httpClient.GetAsync("api/auth/me", cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            if (session.Role == "Seller") return true;
            await session.ClearAsync();
            return false;
        }
        await session.ClearAsync();
        return false;
    }

    public async Task LoginAsync(string login, string password, CancellationToken cancellationToken = default)
    {
        ConfigureClient(clearToken: true);
        using var response = await httpClient.PostAsJsonAsync("api/auth/login", new LoginRequest(login, password), cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken)
            ?? throw new HttpRequestException("A API retornou resposta de login vazia.");
        if (result.Role != "Seller") throw new UnauthorizedAccessException("O aplicativo é destinado a contas de vendedor.");
        await session.SaveAsync(result.UserId, result.AccessToken, result.Name, result.Role);
    }

    public void ConfigureClient(bool clearToken = false)
    {
        httpClient.BaseAddress = new Uri(session.ServerUrl);
        httpClient.Timeout = TimeSpan.FromSeconds(15);
        httpClient.DefaultRequestHeaders.Authorization = clearToken || string.IsNullOrWhiteSpace(session.AccessToken)
            ? null
            : new AuthenticationHeaderValue("Bearer", session.AccessToken);
    }
}
