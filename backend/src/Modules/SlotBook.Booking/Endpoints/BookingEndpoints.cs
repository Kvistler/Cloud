using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using SlotBook.Booking.Data;
using SlotBook.Booking.Services;
using SlotBook.Shared.Auth;
using SlotBook.Shared.Contracts;
using SlotBook.Shared.Messaging;

namespace SlotBook.Booking.Endpoints;

public sealed record CreateBookingRequest(Guid ResourceId, DateTimeOffset Start, DateTimeOffset End, string? Note);

public sealed record BookingDto(
    Guid Id, Guid ResourceId, string ResourceName, string LocationName,
    Guid UserId, string UserEmail, DateTimeOffset Start, DateTimeOffset End,
    BookingStatus Status, string? Note, DateTimeOffset CreatedAt);

public sealed record SlotDto(DateTimeOffset Start, DateTimeOffset End, bool IsFree, bool IsMine, bool IsPast);
public sealed record AvailabilityDto(Guid ResourceId, DateOnly Date, string TimeZoneId, int SlotMinutes, SlotDto[] Slots);

public static class BookingEndpoints
{
    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/resources/{id:guid}/availability", GetAvailability).WithTags("Booking").AllowAnonymous();

        var group = app.MapGroup("/api/bookings").WithTags("Booking").RequireAuthorization();
        group.MapGet("/my", GetMine);
        group.MapPost("/", Create);
        group.MapPost("/{id:guid}/cancel", Cancel);
        group.MapGet("/", GetAll).RequireAuthorization(Policies.AdminOnly);

        return app;
    }

    private static async Task<IResult> GetAvailability(
        Guid id, DateOnly date, ClaimsPrincipal user,
        ICatalogReader catalog, BookingDb db, IOptions<BookingOptions> opt, TimeProvider time, CancellationToken ct)
    {
        var resource = await catalog.GetResourceAsync(id, ct);
        if (resource is null) return Results.NotFound();

        var slotMinutes = opt.Value.SlotMinutes;
        var slots = BookingRules.DaySlots(resource, date, slotMinutes).ToList();
        if (slots.Count == 0)
            return Results.Ok(new AvailabilityDto(id, date, resource.TimeZoneId, slotMinutes, []));

        var from = slots[0].Start;
        var to = slots[^1].End;
        var busy = await db.Bookings.AsNoTracking()
            .Where(b => b.ResourceId == id && b.Status == BookingStatus.Active && b.Start < to && b.End > from)
            .Select(b => new { b.Start, b.End, b.UserId })
            .ToListAsync(ct);

        var me = user.GetUserId();
        var now = time.GetUtcNow();
        var result = slots.Select(s =>
        {
            var hit = busy.FirstOrDefault(b => b.Start < s.End && b.End > s.Start);
            return new SlotDto(s.Start, s.End, hit is null && resource.IsActive, hit is not null && hit.UserId == me, s.Start <= now);
        }).ToArray();

        return Results.Ok(new AvailabilityDto(id, date, resource.TimeZoneId, slotMinutes, result));
    }

    private static async Task<IResult> GetMine(ClaimsPrincipal user, BookingDb db, bool includePast = false)
    {
        var me = user.GetRequiredUserId();
        var query = db.Bookings.AsNoTracking().Where(b => b.UserId == me);
        if (!includePast) query = query.Where(b => b.End > DateTimeOffset.UtcNow);
        return Results.Ok(await query.OrderBy(b => b.Start).Select(b => ToDto(b)).ToListAsync());
    }

    private static async Task<IResult> GetAll(BookingDb db, Guid? resourceId, DateTimeOffset? from, DateTimeOffset? to)
    {
        var query = db.Bookings.AsNoTracking();
        if (resourceId is not null) query = query.Where(b => b.ResourceId == resourceId);
        if (from is not null) query = query.Where(b => b.End > from.Value.ToUniversalTime());
        if (to is not null) query = query.Where(b => b.Start < to.Value.ToUniversalTime());
        return Results.Ok(await query.OrderByDescending(b => b.Start).Take(500).Select(b => ToDto(b)).ToListAsync());
    }

    private static async Task<IResult> Create(
        CreateBookingRequest req, ClaimsPrincipal user,
        ICatalogReader catalog, BookingDb db, IOptions<BookingOptions> opt, TimeProvider time,
        IEventPublisher events, CancellationToken ct)
    {
        var resource = await catalog.GetResourceAsync(req.ResourceId, ct);
        if (resource is null)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["resourceId"] = ["Ресурс не знайдено."] });

        var start = req.Start.ToUniversalTime();
        var end = req.End.ToUniversalTime();
        var now = time.GetUtcNow();

        var errors = BookingRules.Validate(resource, start, end, now, opt.Value);
        if (req.Note?.Length > 300) errors.Add("note", "Примітка задовга (макс. 300 символів).");
        if (errors.HasErrors) return Results.ValidationProblem(errors.ToDictionary());

        var me = user.GetRequiredUserId();
        var activeCount = await db.Bookings.CountAsync(b => b.UserId == me && b.Status == BookingStatus.Active && b.End > now, ct);
        if (activeCount >= opt.Value.MaxActivePerUser)
            return Results.Problem($"Досягнуто ліміт активних бронювань ({opt.Value.MaxActivePerUser}).", statusCode: StatusCodes.Status409Conflict);

        var booking = new BookingEntity
        {
            ResourceId = resource.Id,
            ResourceName = resource.Name,
            LocationName = resource.LocationName,
            UserId = me,
            UserEmail = user.GetEmail() ?? string.Empty,
            Start = start,
            End = end,
            Note = string.IsNullOrWhiteSpace(req.Note) ? null : req.Note.Trim(),
            CreatedAt = now,
        };
        db.Bookings.Add(booking);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ExclusionViolation })
        {
            // Конкурентне бронювання: перевірку виконує сама БД, тому гонки між запитами неможливі.
            return Results.Problem("Цей час уже заброньовано.", statusCode: StatusCodes.Status409Conflict);
        }

        await events.PublishAsync(EventNames.BookingCreated, new BookingCreated(
            booking.Id, booking.ResourceId, booking.ResourceName, booking.LocationName,
            booking.UserId, booking.UserEmail, booking.Start, booking.End, now), ct);

        return Results.Created($"/api/bookings/{booking.Id}", ToDto(booking));
    }

    private static async Task<IResult> Cancel(Guid id, ClaimsPrincipal user, BookingDb db, TimeProvider time, IEventPublisher events)
    {
        var booking = await db.Bookings.FindAsync(id);
        if (booking is null) return Results.NotFound();

        var isAdmin = user.IsInRole(Roles.Admin);
        if (booking.UserId != user.GetRequiredUserId() && !isAdmin) return Results.Forbid();
        if (booking.Status == BookingStatus.Cancelled) return Results.NoContent();
        if (booking.End <= time.GetUtcNow() && !isAdmin)
            return Results.Problem("Не можна скасувати бронювання, яке вже завершилось.", statusCode: StatusCodes.Status409Conflict);

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = time.GetUtcNow();
        await db.SaveChangesAsync();

        await events.PublishAsync(EventNames.BookingCancelled, new BookingCancelled(
            booking.Id, booking.ResourceId, booking.ResourceName, booking.LocationName,
            booking.UserId, booking.UserEmail, booking.Start, booking.End, booking.CancelledAt.Value));

        return Results.NoContent();
    }

    private static BookingDto ToDto(BookingEntity b) =>
        new(b.Id, b.ResourceId, b.ResourceName, b.LocationName, b.UserId, b.UserEmail, b.Start, b.End, b.Status, b.Note, b.CreatedAt);
}
