using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SlotBook.Shared.Messaging;

public static class MessagingExtensions
{
    public static IServiceCollection AddSlotBookMessaging(this IServiceCollection services, IConfiguration config)
    {
        var section = config.GetSection(RabbitMqOptions.SectionName);
        services.Configure<RabbitMqOptions>(section);

        if (string.IsNullOrWhiteSpace(section["Host"]))
            services.AddSingleton<IEventPublisher, NullEventPublisher>();
        else
            services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();

        return services;
    }
}
