using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SlotBook.Booking.Data;
using SlotBook.Booking.Endpoints;
using SlotBook.Booking.Services;
using SlotBook.Shared.Contracts;
using SlotBook.Shared.Web;

namespace SlotBook.Booking;

public static class BookingModule
{
    /// <summary>Потребує зареєстрованого ICatalogReader (у моноліті його дає Catalog-модуль).</summary>
    public static IServiceCollection AddBookingModule(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<BookingDb>(o => o.UseModulePostgres(config, BookingDb.Schema));
        services.Configure<BookingOptions>(config.GetSection(BookingOptions.SectionName));
        return services;
    }

    public static IServiceCollection AddCatalogHttpClient(this IServiceCollection services, IConfiguration config)
    {
        var baseUrl = config["Services:Catalog"]
                      ?? throw new InvalidOperationException("Services:Catalog is not configured.");
        services.AddHttpClient<ICatalogReader, HttpCatalogReader>(c => c.BaseAddress = new Uri(baseUrl))
                .AddStandardResilienceHandler();
        return services;
    }

    public static IEndpointRouteBuilder MapBookingModule(this IEndpointRouteBuilder app) => app.MapBookingEndpoints();

    public static async Task InitializeBookingModuleAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<BookingDb>().Database.MigrateAsync();
    }
}
