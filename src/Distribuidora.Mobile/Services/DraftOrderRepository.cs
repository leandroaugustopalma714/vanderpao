using Distribuidora.Mobile.Models;
using SQLite;
using System.Text.Json;
using Distribuidora.Core.Contracts;

namespace Distribuidora.Mobile.Services;

public sealed class DraftOrderRepository
{
    private readonly SQLiteAsyncConnection _database = new(Path.Combine(FileSystem.AppDataDirectory, "vanderpao.db3"));
    private bool _initialized;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public async Task<IReadOnlyList<DraftCycleRecord>> GetAllAsync(int sellerId, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        return await _database.Table<DraftCycleRecord>().Where(item => item.SellerId == sellerId)
            .OrderByDescending(item => item.CreatedAtUtc).ToListAsync();
    }

    public async Task<DraftCycleRecord?> GetAsync(Guid id, int sellerId, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        return await _database.Table<DraftCycleRecord>().Where(item => item.Id == id.ToString() && item.SellerId == sellerId).FirstOrDefaultAsync();
    }

    public async Task SaveAsync(DraftCycleRecord record, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        await _database.InsertOrReplaceAsync(record);
    }

    public async Task SetInactiveAsync(int sellerId, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        var active = await _database.Table<DraftCycleRecord>().Where(item => item.SellerId == sellerId && item.IsActive).ToListAsync();
        foreach (var item in active) { item.IsActive = false; await _database.UpdateAsync(item); }
    }

    public async Task SaveRouteAsync(ActiveRouteDto route, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        await _database.InsertOrReplaceAsync(new CachedRouteRecord
        {
            SellerId = route.SellerId,
            RoutePlanId = route.RoutePlanId,
            EffectiveAtUtc = route.EffectiveAtUtc,
            SyncedAtUtc = DateTime.UtcNow,
            VisitsJson = JsonSerializer.Serialize(route.Visits)
        });
    }

    public async Task<ActiveRouteDto?> GetCachedRouteAsync(int sellerId, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        var route = await _database.Table<CachedRouteRecord>().Where(item => item.SellerId == sellerId).FirstOrDefaultAsync();
        if (route is null) return null;
        var visits = JsonSerializer.Deserialize<List<RouteVisitDto>>(route.VisitsJson) ?? [];
        return new ActiveRouteDto(route.SellerId, route.EffectiveAtUtc, route.RoutePlanId, visits);
    }

    public async Task SavePaymentMethodsAsync(IEnumerable<PaymentMethodDto> methods, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        var now = DateTime.UtcNow;
        foreach (var method in methods)
            await _database.InsertOrReplaceAsync(new CachedPaymentMethod
            { Id = method.Id, Name = method.Name, Active = method.Active, SyncedAtUtc = now });
    }

    public async Task<IReadOnlyList<PaymentMethodDto>> GetPaymentMethodsAsync(CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        return (await _database.Table<CachedPaymentMethod>().Where(item => item.Active).OrderBy(item => item.Name).ToListAsync())
            .Select(item => new PaymentMethodDto(item.Id, item.Name, item.Active)).ToArray();
    }

    private async Task InitializeAsync(CancellationToken cancellationToken)
    {
        if (_initialized) return;
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_initialized) return;
            await _database.CreateTableAsync<DraftCycleRecord>();
            await _database.CreateTableAsync<CachedRouteRecord>();
            await _database.CreateTableAsync<CachedPaymentMethod>();
            _initialized = true;
        }
        finally { _lock.Release(); }
    }
}
