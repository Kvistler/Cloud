using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SlotBook.Notifications.Data;
using SlotBook.Notifications.Endpoints;
using SlotBook.Notifications.Services;
using SlotBook.Shared.Messaging;
using SlotBook.Shared.Web;

namespace SlotBook.Notifications;

public static class NotificationsModule
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<NotificationsDb>(o => o.UseModulePostgres(config, NotificationsDb.Schema));
        services.Configure<RabbitMqOptions>(config.GetSection(RabbitMqOptions.SectionName));
        if (!string.IsNullOrWhiteSpace(config[$"{RabbitMqOptions.SectionName}:Host"]))
            services.AddHostedService<BookingEventsConsumer>();
        return services;
    }

    public static IEndpointRouteBuilder MapNotificationsModule(this IEndpointRouteBuilder app) => app.MapNotificationEndpoints();

    public static async Task InitializeNotificationsModuleAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<NotificationsDb>().Database.MigrateAsync();
    }
}
