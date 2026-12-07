using System.Net.Http.Json;
using Distribuidora.Core.Contracts;

namespace Distribuidora.Web.Services;

public sealed class DistribuidoraApiClient(HttpClient httpClient)
{
    public async Task<IReadOnlyList<ProductDto>> GetProductsAsync(string validity = "all", int days = 15, CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<ProductDto>>($"api/products?activeOnly=false&validity={validity}&days={days}", cancellationToken) ?? [];

    public async Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<CustomerDto>>("api/customers", cancellationToken) ?? [];

    public Task<CustomerDto?> GetCustomerAsync(int id, CancellationToken cancellationToken = default) =>
        httpClient.GetFromJsonAsync<CustomerDto>($"api/customers/{id}", cancellationToken);

    public async Task UpdateCustomerProfileAsync(int id, UpdateCustomerProfileRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PutAsJsonAsync($"api/customers/{id}", request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task SetCustomerActiveAsync(int id, bool active, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PatchAsJsonAsync($"api/customers/{id}/active", new { active }, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<UserDto>> GetSellersAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<UserDto>>("api/users/sellers", cancellationToken) ?? [];

    public async Task<IReadOnlyList<PaymentMethodDto>> GetPaymentMethodsAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<PaymentMethodDto>>("api/payment-methods?activeOnly=false", cancellationToken) ?? [];

    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<CategoryDto>>("api/categories?activeOnly=false", cancellationToken) ?? [];

    public async Task SaveCategoryAsync(int? id, string name, CancellationToken cancellationToken = default)
    {
        using var response = id is null
            ? await httpClient.PostAsJsonAsync("api/categories", new SaveCategoryRequest(name), cancellationToken)
            : await httpClient.PutAsJsonAsync($"api/categories/{id}", new SaveCategoryRequest(name), cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task SetCategoryActiveAsync(int id, bool active, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PatchAsJsonAsync($"api/categories/{id}/active", new { active }, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task CreatePaymentMethodAsync(string name, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync("api/payment-methods", new SavePaymentMethodRequest(name), cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task SetPaymentMethodActiveAsync(int id, bool active, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PatchAsJsonAsync($"api/payment-methods/{id}/active", new { active }, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<OrderGeneralSummaryDto>> GetOrderGeneralsAsync(string status = "", CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<OrderGeneralSummaryDto>>($"api/order-generals?status={Uri.EscapeDataString(status)}", cancellationToken) ?? [];

    public async Task<IReadOnlyList<SaleListDto>> GetSalesAsync(int? customerId = null, int? sellerId = null,
        DateOnly? from = null, DateOnly? to = null, CancellationToken cancellationToken = default)
    {
        var query = new List<string>();
        if (customerId is > 0) query.Add($"customerId={customerId}");
        if (sellerId is > 0) query.Add($"sellerId={sellerId}");
        if (from is not null) query.Add($"from={from:yyyy-MM-dd}");
        if (to is not null) query.Add($"to={to:yyyy-MM-dd}");
        return await httpClient.GetFromJsonAsync<List<SaleListDto>>($"api/sales?{string.Join('&', query)}", cancellationToken) ?? [];
    }

    public Task<CutPreviewDto?> GetCutPreviewAsync(Guid id, CancellationToken cancellationToken = default) =>
        httpClient.GetFromJsonAsync<CutPreviewDto>($"api/order-generals/{id}/cut-preview", cancellationToken);

    public async Task SetCutAsync(Guid id, SetCutRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PutAsJsonAsync($"api/order-generals/{id}/cut", request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<OrderConfirmationDto?> ConfirmOrderGeneralAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsync($"api/order-generals/{id}/confirm", null, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderConfirmationDto>(cancellationToken);
    }

    public async Task CancelOrderGeneralAsync(Guid id, string reason, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync($"api/order-generals/{id}/cancel", new CancelOrderGeneralRequest(reason), cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<ReceivableListDto>> GetReceivablesAsync(string status = "all", CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<ReceivableListDto>>($"api/receivables?status={Uri.EscapeDataString(status)}", cancellationToken) ?? [];

    public Task<ReceivablePaymentPreviewDto?> PreviewReceivableAsync(long id, DateOnly receivedDate, CancellationToken cancellationToken = default) =>
        httpClient.GetFromJsonAsync<ReceivablePaymentPreviewDto>($"api/receivables/{id}/preview?receivedDate={receivedDate:yyyy-MM-dd}", cancellationToken);

    public async Task<ReceivablePaymentPreviewDto?> ReceiveReceivableAsync(long id, DateOnly receivedDate, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync($"api/receivables/{id}/receive", new ReceiveReceivableRequest(receivedDate), cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ReceivablePaymentPreviewDto>(cancellationToken);
    }

    public Task<ActiveRouteDto?> GetActiveRouteAsync(int sellerId, CancellationToken cancellationToken = default) =>
        httpClient.GetFromJsonAsync<ActiveRouteDto>($"api/routes/active?sellerId={sellerId}", cancellationToken);

    public async Task<IReadOnlyList<RoutePlanDto>> GetRoutePlansAsync(int sellerId, CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<RoutePlanDto>>($"api/routes/sellers/{sellerId}/plans", cancellationToken) ?? [];

    public async Task ScheduleRouteAsync(ScheduleRouteRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync("api/routes/plans", request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync("api/auth/login", request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken)
            ?? throw new HttpRequestException("A API retornou uma resposta de login vazia.");
    }

    public async Task<UserDto?> CreateSellerAsync(CreateSellerRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync("api/users/sellers", request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<UserDto>(cancellationToken);
    }

    public async Task SetSellerActiveAsync(int id, bool active, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PatchAsJsonAsync($"api/users/{id}/active", new { active }, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public Task<ProductDto?> GetProductAsync(int id, CancellationToken cancellationToken = default) =>
        httpClient.GetFromJsonAsync<ProductDto>($"api/products/{id}", cancellationToken);

    public async Task<ProductDto?> CreateProductAsync(SaveProductRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync("api/products", request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductDto>(cancellationToken);
    }

    public async Task UpdateProductAsync(int id, SaveProductRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PutAsJsonAsync($"api/products/{id}", request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task SetProductActiveAsync(int id, bool active, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PatchAsJsonAsync($"api/products/{id}/active", new { active }, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<CustomerDto?> CreateCustomerAsync(SaveCustomerRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync("api/customers", request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CustomerDto>(cancellationToken);
    }

    public async Task AssignCustomerToSellerAsync(int customerId, int sellerId, int visitCode, int visitOrder, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PutAsJsonAsync($"api/customers/{customerId}/route",
            new AssignCustomerRouteRequest(sellerId, visitCode, visitOrder), cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
