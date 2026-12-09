using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace SlotBook.Shared.Web;

public static class DbExtensions
{
    public const string DefaultConnectionName = "Default";

    /// <summary>
    /// Кожен модуль має свій DbContext і свою схему в PostgreSQL
    /// (identity / catalog / booking), а також свою таблицю історії міграцій.
    /// Тому при переході на мікросервіси кожну схему можна винести в окрему БД.
    /// </summary>
    public static DbContextOptionsBuilder UseModulePostgres(
        this DbContextOptionsBuilder options, IConfiguration config, string schema, string? connectionName = null)
    {
        var cs = config.GetConnectionString(connectionName ?? DefaultConnectionName)
                 ?? throw new InvalidOperationException($"Connection string '{connectionName ?? DefaultConnectionName}' is not configured.");
        return options.UseNpgsql(cs, o => o.MigrationsHistoryTable("__EFMigrationsHistory", schema));
    }
}
