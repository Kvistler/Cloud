namespace SlotBook.Booking.Services;

public sealed class BookingOptions
{
    public const string SectionName = "Booking";

    /// <summary>Тривалість одного слоту, хв.</summary>
    public int SlotMinutes { get; set; } = 60;

    /// <summary>Максимальна тривалість одного бронювання, хв.</summary>
    public int MaxDurationMinutes { get; set; } = 8 * 60;

    /// <summary>На скільки днів наперед можна бронювати.</summary>
    public int MaxDaysAhead { get; set; } = 30;

    /// <summary>Максимум активних майбутніх бронювань на користувача.</summary>
    public int MaxActivePerUser { get; set; } = 10;
}
