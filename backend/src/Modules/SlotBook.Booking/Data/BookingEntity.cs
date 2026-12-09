namespace SlotBook.Booking.Data;

public enum BookingStatus
{
    Active,
    Cancelled,
}

public sealed class BookingEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ResourceId { get; set; }
    public Guid UserId { get; set; }

    // Знімок даних на момент бронювання: модуль не залежить від таблиць інших модулів.
    public string UserEmail { get; set; } = string.Empty;
    public string ResourceName { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;

    /// <summary>Початок/кінець в UTC.</summary>
    public DateTimeOffset Start { get; set; }
    public DateTimeOffset End { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Active;
    public string? Note { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
}
