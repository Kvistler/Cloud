namespace SlotBook.Shared.Contracts;

/// <summary>
/// Те, що модулю бронювання потрібно знати про ресурс з каталогу.
/// У моноліті реалізація викликає модуль Catalog напряму (in-process),
/// у мікросервісній версії буде HTTP-клієнт до Catalog-сервісу.
/// </summary>
public interface ICatalogReader
{
    Task<ResourceInfo?> GetResourceAsync(Guid resourceId, CancellationToken ct = default);
}

public sealed record ResourceInfo(
    Guid Id,
    string Name,
    bool IsActive,
    Guid LocationId,
    string LocationName,
    string TimeZoneId,
    TimeOnly OpenFrom,
    TimeOnly OpenTo);
