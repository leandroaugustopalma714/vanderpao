using System.Net.Http.Json;
using Distribuidora.Core.Contracts;
using Distribuidora.Mobile.Models;

namespace Distribuidora.Mobile.Services;

public sealed class CatalogSyncService(HttpClient httpClient, LocalCatalogRepository localCatalog, ApiSession session)
{
    public async Task<int> SynchronizeAsync(CancellationToken cancellationToken = default)
    {
        httpClient.BaseAddress = new Uri(session.ServerUrl);
        httpClient.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(session.AccessToken)
            ? null
            : new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", session.AccessToken);
        var products = await httpClient.GetFromJsonAsync<List<ProductDto>>(
            "api/products?activeOnly=false", cancellationToken) ?? [];
        await localCatalog.SaveProductsAsync(products.Select(product => new CachedProduct
        {
            Id = product.Id,
            Code = product.Code,
            Name = product.Name,
            GroupName = product.GroupName,
            Description = product.Description,
            Unit = product.Unit,
            Price = product.Price,
            AvailableStock = product.AvailableStock,
            ExpirationDate = product.ExpirationDate.ToDateTime(TimeOnly.MinValue),
            Active = product.Active,
            SyncedAtUtc = DateTime.UtcNow
        }), cancellationToken);
        return products.Count(product => product.Active);
    }
}
