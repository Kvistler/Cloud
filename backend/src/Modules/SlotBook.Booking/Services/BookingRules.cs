using SlotBook.Shared.Contracts;
using SlotBook.Shared.Web;

namespace SlotBook.Booking.Services;

/// <summary>Чисті правила валідації бронювань (без БД), щоб їх легко було тестувати.</summary>
public static class BookingRules
{
    public static ValidationErrors Validate(
        ResourceInfo resource, DateTimeOffset start, DateTimeOffset end, DateTimeOffset now, BookingOptions opt)
    {
        var errors = new ValidationErrors();
        if (!resource.IsActive) errors.Add("resourceId", "Ресурс недоступний для бронювання.");
        if (end <= start) return errors.Add("end", "Кінець має бути пізніше за початок.");

        var duration = end - start;
        errors.AddIf(duration.TotalMinutes % opt.SlotMinutes != 0, "end", $"Тривалість має бути кратною {opt.SlotMinutes} хв.");
        errors.AddIf(duration.TotalMinutes > opt.MaxDurationMinutes, "end", $"Максимальна тривалість — {opt.MaxDurationMinutes / 60} год.");
        errors.AddIf(start <= now, "start", "Не можна бронювати час у минулому.");
        errors.AddIf(start > now.AddDays(opt.MaxDaysAhead), "start", $"Бронювати можна не більше ніж на {opt.MaxDaysAhead} днів наперед.");

        var tz = TimeZoneInfo.FindSystemTimeZoneById(resource.TimeZoneId);
        var localStart = TimeZoneInfo.ConvertTime(start, tz);
        var localEnd = TimeZoneInfo.ConvertTime(end, tz);

        var startMinutes = (int)(TimeOnly.FromDateTime(localStart.DateTime) - resource.OpenFrom).TotalMinutes;
        errors.AddIf(startMinutes % opt.SlotMinutes != 0 || localStart.Second != 0 || localStart.Millisecond != 0,
            "start", "Початок має збігатися з початком слоту.");

        var withinHours =
            DateOnly.FromDateTime(localStart.DateTime) == DateOnly.FromDateTime(localEnd.DateTime)
            && TimeOnly.FromDateTime(localStart.DateTime) >= resource.OpenFrom
            && TimeOnly.FromDateTime(localEnd.DateTime) <= resource.OpenTo;
        errors.AddIf(!withinHours, "start",
            $"Бронювання має бути в межах годин роботи локації ({resource.OpenFrom:HH\\:mm}–{resource.OpenTo:HH\\:mm}, {resource.TimeZoneId}).");

        return errors;
    }

    /// <summary>Сітка слотів на локальну дату локації, з переведенням в UTC.</summary>
    public static IEnumerable<(DateTimeOffset Start, DateTimeOffset End)> DaySlots(ResourceInfo resource, DateOnly date, int slotMinutes)
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById(resource.TimeZoneId);
        for (var t = resource.OpenFrom; t < resource.OpenTo; t = t.AddMinutes(slotMinutes))
        {
            var localStart = date.ToDateTime(t, DateTimeKind.Unspecified);
            var utcStart = TimeZoneInfo.ConvertTimeToUtc(localStart, tz);
            yield return (new DateTimeOffset(utcStart, TimeSpan.Zero), new DateTimeOffset(utcStart.AddMinutes(slotMinutes), TimeSpan.Zero));
            if (t.AddMinutes(slotMinutes) <= t) yield break; // захист від переходу через північ
        }
    }
}
