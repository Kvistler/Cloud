using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SlotBook.Catalog.Data;
using SlotBook.Catalog.Endpoints;
using SlotBook.Catalog.Services;
using SlotBook.Shared.Contracts;
using SlotBook.Shared.Web;

namespace SlotBook.Catalog;

public static class CatalogModule
{
    public static IServiceCollection AddCatalogModule(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<CatalogDb>(o => o.UseModulePostgres(config, CatalogDb.Schema));
        services.AddScoped<ICatalogReader, CatalogReader>();
        return services;
    }

    public static IEndpointRouteBuilder MapCatalogModule(this IEndpointRouteBuilder app) => app.MapCatalogEndpoints();

    /// <summary>Міграції + демо-дані, якщо каталог порожній і SeedDemoData=true.</summary>
    public static async Task InitializeCatalogModuleAsync(this IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDb>();
        await db.Database.MigrateAsync();

        if (!config.GetValue("SeedDemoData", false) || await db.Locations.AnyAsync()) return;

        db.Locations.AddRange(
            new Location
            {
                Name = "Коворкінг «Політех»", Address = "Київ, просп. Берестейський, 37",
                OpenFrom = new(8, 0), OpenTo = new(20, 0),
                Resources =
                {
                    new Resource { Name = "Стіл A1", Type = ResourceType.Desk, Capacity = 1, Description = "Біля вікна, монітор 27\"" },
                    new Resource { Name = "Стіл A2", Type = ResourceType.Desk, Capacity = 1 },
                    new Resource { Name = "Стіл A3", Type = ResourceType.Desk, Capacity = 1, Description = "Тиха зона" },
                    new Resource { Name = "Переговорна «Сікорський»", Type = ResourceType.MeetingRoom, Capacity = 8, Description = "Проєктор, дошка" },
                },
            },
            new Location
            {
                Name = "Офіс «Поділ»", Address = "Київ, вул. Сагайдачного, 10",
                OpenFrom = new(9, 0), OpenTo = new(18, 0),
                Resources =
                {
                    new Resource { Name = "Переговорна Small", Type = ResourceType.MeetingRoom, Capacity = 4 },
                    new Resource { Name = "Переговорна Large", Type = ResourceType.MeetingRoom, Capacity = 12, Description = "Відеоконференції" },
                    new Resource { Name = "Стіл B1", Type = ResourceType.Desk, Capacity = 1 },
                },
            });
        await db.SaveChangesAsync();
    }
}
