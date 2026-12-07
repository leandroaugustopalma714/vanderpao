using System.Net.Http.Headers;
using System.Net.Http.Json;
using Distribuidora.Core.Contracts;
using Distribuidora.Mobile.Models;

namespace Distribuidora.Mobile.Services;

public sealed class SalesApiService(HttpClient httpClient, ApiSession session, DraftOrderRepository drafts)
{
    public async Task<ActiveRouteDto> SynchronizeRouteAsync(CancellationToken cancellationToken = default)
    {
        Configure();
        var route = await httpClient.GetFromJsonAsync<ActiveRouteDto>("api/routes/active", cancellationToken)
            ?? throw new HttpRequestException("A API retornou uma rota vazia.");
        await drafts.SaveRouteAsync(route, cancellationToken);
        return route;
    }

    public async Task<ActiveRouteDto?> GetCachedRouteAsync(CancellationToken cancellationToken = default) =>
        await drafts.GetCachedRouteAsync(session.UserId, cancellationToken);

    public async Task<IReadOnlyList<PaymentMethodDto>> GetPaymentMethodsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            Configure();
            var methods = await httpClient.GetFromJsonAsync<List<PaymentMethodDto>>("api/payment-methods", cancellationToken) ?? [];
            await drafts.SavePaymentMethodsAsync(methods, cancellationToken);
            return methods;
        }
        catch (HttpRequestException) { return await drafts.GetPaymentMethodsAsync(cancellationToken); }
    }

    public async Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(CancellationToken cancellationToken = default)
    {
        Configure();
        return await httpClient.GetFromJsonAsync<List<CustomerDto>>("api/customers", cancellationToken) ?? [];
    }

    public async Task<CustomerDto?> CreateCustomerAsync(SaveCustomerRequest request, CancellationToken cancellationToken = default)
    {
        Configure();
        using var response = await httpClient.PostAsJsonAsync("api/customers", request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CustomerDto>(cancellationToken);
    }

    public async Task<CustomerHistoryDto?> GetCustomerHistoryAsync(int customerId, CancellationToken cancellationToken = default)
    {
        Configure();
        return await httpClient.GetFromJsonAsync<CustomerHistoryDto>($"api/customers/{customerId}/history", cancellationToken);
    }

    public async Task<OrderGeneralSummaryDto?> FindBySendIdAsync(Guid sendId, CancellationToken cancellationToken = default)
    {
        Configure();
        using var response = await httpClient.GetAsync($"api/order-generals/by-send/{sendId}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderGeneralSummaryDto>(cancellationToken);
    }

    public async Task<OrderGeneralSummaryDto?> SubmitAsync(SubmitOrderGeneralRequest request, CancellationToken cancellationToken = default)
    {
        Configure();
        using var response = await httpClient.PostAsJsonAsync("api/order-generals", request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderGeneralSummaryDto>(cancellationToken);
    }

    public async Task<MobileOrderGeneralResultDto?> GetOrderResultAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        Configure();
        return await httpClient.GetFromJsonAsync<MobileOrderGeneralResultDto>($"api/order-generals/{batchId}/result", cancellationToken);
    }

    private void Configure()
    {
        httpClient.BaseAddress = new Uri(session.ServerUrl);
        httpClient.Timeout = TimeSpan.FromSeconds(20);
        httpClient.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(session.AccessToken)
            ? null : new AuthenticationHeaderValue("Bearer", session.AccessToken);
    }
}
