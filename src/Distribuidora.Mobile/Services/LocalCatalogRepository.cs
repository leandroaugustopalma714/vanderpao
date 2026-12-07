using Distribuidora.Mobile.Models;
using SQLite;

namespace Distribuidora.Mobile.Services;

public sealed class LocalCatalogRepository
{
    private readonly SQLiteAsyncConnection _database = new(
        Path.Combine(FileSystem.AppDataDirectory, "vanderpao.db3"));
    private bool _initialized;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);

    public async Task<IReadOnlyList<CachedProduct>> GetActiveProductsAsync(CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        return await _database.Table<CachedProduct>().Where(product => product.Active)
            .OrderBy(product => product.Name).ToListAsync();
    }

    public async Task<int> GetProductCountAsync(CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        return await _database.Table<CachedProduct>().CountAsync();
    }

    public async Task SaveProductsAsync(IEnumerable<CachedProduct> products, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        await _database.RunInTransactionAsync(connection =>
        {
            foreach (var product in products) connection.InsertOrReplace(product);
        });
    }

    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_initialized) return;
        await _initializationLock.WaitAsync(cancellationToken);
        try
        {
            if (_initialized) return;
            await _database.CreateTableAsync<CachedProduct>();
            var columns = await _database.QueryAsync<SqliteColumn>("PRAGMA table_info(products)");
            if (columns.All(column => column.Name != nameof(CachedProduct.ExpirationDate)))
            {
                await _database.ExecuteAsync("ALTER TABLE products ADD COLUMN ExpirationDate TEXT NULL");
            }
            _initialized = true;
        }
        finally { _initializationLock.Release(); }
    }

    private sealed class SqliteColumn
    {
        public string Name { get; set; } = string.Empty;
    }
}
