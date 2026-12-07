using System.Data;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace Distribuidora.Api.Data;

public static partial class SchemaInitializer
{
    public static async Task InitializeAsync(DistribuidoraDbContext database, CancellationToken cancellationToken = default)
    {
        if (await database.Database.EnsureCreatedAsync(cancellationToken)) return;

        await database.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            if (await TableExistsAsync(database, "products", cancellationToken))
            {
                await EnsureColumnAsync(database, "products", "ExpirationDate",
                    "ALTER TABLE `products` ADD COLUMN `ExpirationDate` date NOT NULL DEFAULT '1000-01-01'", cancellationToken);
                await EnsureIntegerStockAsync(database, cancellationToken);
            }
            if (await TableExistsAsync(database, "customers", cancellationToken))
            {
                await EnsureColumnAsync(database, "customers", "SellerId",
                    "ALTER TABLE `customers` ADD COLUMN `SellerId` int NULL", cancellationToken);
                await EnsureColumnAsync(database, "customers", "VisitCode",
                    "ALTER TABLE `customers` ADD COLUMN `VisitCode` int NOT NULL DEFAULT 0", cancellationToken);
                await EnsureColumnAsync(database, "customers", "VisitOrder",
                    "ALTER TABLE `customers` ADD COLUMN `VisitOrder` int NOT NULL DEFAULT 0", cancellationToken);
                await EnsureColumnAsync(database, "customers", "RouteEffectiveAtUtc",
                    "ALTER TABLE `customers` ADD COLUMN `RouteEffectiveAtUtc` datetime(6) NULL", cancellationToken);
            }

            foreach (var raw in database.Database.GenerateCreateScript().Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var statement = raw.Trim();
                var table = CreateTableRegex().Match(statement);
                if (table.Success)
                {
                    await ExecuteAsync(database, $"CREATE TABLE IF NOT EXISTS {statement[(statement.IndexOf("TABLE", StringComparison.OrdinalIgnoreCase) + 5)..]}", cancellationToken);
                    continue;
                }
                var index = CreateIndexRegex().Match(statement);
                if (index.Success)
                {
                    var indexName = index.Groups[1].Value;
                    var tableName = index.Groups[2].Value;
                    if (!await IndexExistsAsync(database, tableName, indexName, cancellationToken))
                        await ExecuteAsync(database, statement, cancellationToken);
                }
            }

            if (await TableExistsAsync(database, "customers", cancellationToken) && await TableExistsAsync(database, "users", cancellationToken))
            {
                var hasSellerForeignKey = await ScalarAsync(database,
                    "SELECT COUNT(*) FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'customers' AND COLUMN_NAME = 'SellerId' AND REFERENCED_TABLE_NAME = 'users'",
                    cancellationToken);
                if (hasSellerForeignKey == 0)
                    await ExecuteAsync(database, "ALTER TABLE `customers` ADD CONSTRAINT `FK_customers_users_SellerId` FOREIGN KEY (`SellerId`) REFERENCES `users` (`Id`) ON DELETE RESTRICT", cancellationToken);
                await EnsureIndexAsync(database, "customers", "IX_customers_SellerId_VisitCode",
                    "CREATE UNIQUE INDEX `IX_customers_SellerId_VisitCode` ON `customers` (`SellerId`, `VisitCode`)", cancellationToken);
                await EnsureIndexAsync(database, "customers", "IX_customers_SellerId_VisitOrder",
                    "CREATE UNIQUE INDEX `IX_customers_SellerId_VisitOrder` ON `customers` (`SellerId`, `VisitOrder`)", cancellationToken);
            }
        }
        finally { await database.Database.CloseConnectionAsync(); }
    }

    private static async Task EnsureIntegerStockAsync(DistribuidoraDbContext database, CancellationToken cancellationToken)
    {
        var columnType = await TextScalarAsync(database,
            "SELECT DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'products' AND COLUMN_NAME = 'AvailableStock'",
            cancellationToken);
        if (columnType is null || columnType is "int" or "tinyint" or "smallint" or "mediumint" or "bigint") return;
        var fractionalRows = await ScalarAsync(database, "SELECT COUNT(*) FROM `products` WHERE `AvailableStock` <> TRUNCATE(`AvailableStock`, 0)", cancellationToken);
        if (fractionalRows != 0)
            throw new InvalidOperationException("O estoque atual contém frações. Corrija manualmente essas quantidades para unidades inteiras antes de iniciar a API; nenhum valor foi arredondado automaticamente.");
        await ExecuteAsync(database, "ALTER TABLE `products` MODIFY COLUMN `AvailableStock` int NOT NULL", cancellationToken);
    }

    private static async Task EnsureColumnAsync(DistribuidoraDbContext database, string table, string column,
        string alterSql, CancellationToken cancellationToken)
    {
        var exists = await ScalarAsync(database,
            "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @table AND COLUMN_NAME = @column",
            cancellationToken, ("@table", table), ("@column", column));
        if (exists == 0) await ExecuteAsync(database, alterSql, cancellationToken);
    }

    private static async Task EnsureIndexAsync(DistribuidoraDbContext database, string table, string index,
        string createSql, CancellationToken cancellationToken)
    {
        if (!await IndexExistsAsync(database, table, index, cancellationToken)) await ExecuteAsync(database, createSql, cancellationToken);
    }

    private static async Task<bool> TableExistsAsync(DistribuidoraDbContext database, string table, CancellationToken cancellationToken) =>
        await ScalarAsync(database, "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @table",
            cancellationToken, ("@table", table)) > 0;

    private static async Task<bool> IndexExistsAsync(DistribuidoraDbContext database, string table, string index, CancellationToken cancellationToken) =>
        await ScalarAsync(database, "SELECT COUNT(*) FROM INFORMATION_SCHEMA.STATISTICS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @table AND INDEX_NAME = @index",
            cancellationToken, ("@table", table), ("@index", index)) > 0;

    private static async Task<long> ScalarAsync(DistribuidoraDbContext database, string sql, CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        await using var command = database.Database.GetDbConnection().CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
    }

    private static async Task<string?> TextScalarAsync(DistribuidoraDbContext database, string sql, CancellationToken cancellationToken)
    {
        await using var command = database.Database.GetDbConnection().CreateCommand();
        command.CommandText = sql;
        return Convert.ToString(await command.ExecuteScalarAsync(cancellationToken));
    }

    private static async Task ExecuteAsync(DistribuidoraDbContext database, string sql, CancellationToken cancellationToken)
    {
        await using var command = database.Database.GetDbConnection().CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    [GeneratedRegex("CREATE\\s+TABLE\\s+`[^`]+`", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CreateTableRegex();

    [GeneratedRegex("CREATE\\s+(?:UNIQUE\\s+)?INDEX\\s+`([^`]+)`\\s+ON\\s+`([^`]+)`", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CreateIndexRegex();
}
