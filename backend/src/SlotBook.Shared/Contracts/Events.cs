namespace SlotBook.Shared.Contracts;

public static class EventNames
{
    public const string BookingCreated = "booking.created";
    public const string BookingCancelled = "booking.cancelled";
}

public sealed record BookingCreated(
    Guid BookingId, Guid ResourceId, string ResourceName, string LocationName,
    Guid UserId, string UserEmail, DateTimeOffset Start, DateTimeOffset End, DateTimeOffset OccurredAt);

public sealed record BookingCancelled(
    Guid BookingId, Guid ResourceId, string ResourceName, string LocationName,
    Guid UserId, string UserEmail, DateTimeOffset Start, DateTimeOffset End, DateTimeOffset OccurredAt);
