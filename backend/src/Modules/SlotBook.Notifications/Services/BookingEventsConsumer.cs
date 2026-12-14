using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SlotBook.Notifications.Data;
using SlotBook.Shared.Contracts;
using SlotBook.Shared.Messaging;

namespace SlotBook.Notifications.Services;

public sealed class BookingEventsConsumer(
    IOptions<RabbitMqOptions> options,
    IServiceScopeFactory scopes,
    TimeProvider time,
    ILogger<BookingEventsConsumer> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly RabbitMqOptions _opt = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "RabbitMQ consumer stopped, reconnecting in 5 s");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task ConsumeAsync(CancellationToken ct)
    {
        var factory = new ConnectionFactory
        {
            HostName = _opt.Host,
            Port = _opt.Port,
            UserName = _opt.UserName,
            Password = _opt.Password,
            ClientProvidedName = "slotbook-notifications",
        };
        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);

        await channel.ExchangeDeclareAsync(_opt.Exchange, ExchangeType.Topic, durable: true, cancellationToken: ct);
        await channel.QueueDeclareAsync(_opt.BookingQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        await channel.QueueBindAsync(_opt.BookingQueue, _opt.Exchange, "booking.*", cancellationToken: ct);
        await channel.BasicQosAsync(0, 20, false, ct);

        var closed = new TaskCompletionSource();
        connection.ConnectionShutdownAsync += (_, _) => { closed.TrySetResult(); return Task.CompletedTask; };

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                await HandleAsync(ea, ct);
                await channel.BasicAckAsync(ea.DeliveryTag, false, ct);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to handle {RoutingKey}", ea.RoutingKey);
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false, ct);
            }
        };

        await channel.BasicConsumeAsync(_opt.BookingQueue, autoAck: false, consumer, ct);
        logger.LogInformation("Consuming {Queue}", _opt.BookingQueue);
        await Task.WhenAny(closed.Task, Task.Delay(Timeout.Infinite, ct));
        ct.ThrowIfCancellationRequested();
        throw new InvalidOperationException("RabbitMQ connection closed");
    }

    private async Task HandleAsync(BasicDeliverEventArgs ea, CancellationToken ct)
    {
        var messageId = ea.BasicProperties.MessageId ?? $"{ea.RoutingKey}:{ea.DeliveryTag}";

        var notification = ea.RoutingKey switch
        {
            EventNames.BookingCreated => FromCreated(JsonSerializer.Deserialize<BookingCreated>(ea.Body.Span, Json)!),
            EventNames.BookingCancelled => FromCancelled(JsonSerializer.Deserialize<BookingCancelled>(ea.Body.Span, Json)!),
            _ => null,
        };
        if (notification is null) return;

        notification.MessageId = messageId;
        notification.CreatedAt = time.GetUtcNow();

        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<NotificationsDb>();
        if (await db.Notifications.AnyAsync(n => n.MessageId == messageId, ct)) return;

        db.Notifications.Add(notification);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Notification {Type} for {Email}", notification.Type, notification.UserEmail);
    }

    private static Notification FromCreated(BookingCreated e) => new()
    {
        Type = "BookingCreated",
        BookingId = e.BookingId, UserId = e.UserId, UserEmail = e.UserEmail,
        ResourceName = e.ResourceName, LocationName = e.LocationName, Start = e.Start, End = e.End,
    };

    private static Notification FromCancelled(BookingCancelled e) => new()
    {
        Type = "BookingCancelled",
        BookingId = e.BookingId, UserId = e.UserId, UserEmail = e.UserEmail,
        ResourceName = e.ResourceName, LocationName = e.LocationName, Start = e.Start, End = e.End,
    };
}
