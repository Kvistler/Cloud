namespace SlotBook.Shared.Messaging;

public interface IEventPublisher
{
    Task PublishAsync<T>(string routingKey, T message, CancellationToken ct = default) where T : notnull;
}

public sealed class NullEventPublisher : IEventPublisher
{
    public Task PublishAsync<T>(string routingKey, T message, CancellationToken ct = default) where T : notnull =>
        Task.CompletedTask;
}
