using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using SlotBook.Notifications.Data;
using SlotBook.Shared.Auth;

namespace SlotBook.Notifications.Endpoints;

public sealed record NotificationDto(
    Guid Id, string Type, Guid BookingId, string UserEmail,
    string ResourceName, string LocationName, DateTimeOffset Start, DateTimeOffset End, DateTimeOffset CreatedAt);

public static class NotificationEndpoints
{
    public static IEndpointRouteBuilder MapNotificationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/notifications").WithTags("Notifications").RequireAuthorization();
        group.MapGet("/my", GetMine);
        group.MapGet("/", GetAll).RequireAuthorization(Policies.AdminOnly);
        return app;
    }

    private static async Task<IResult> GetMine(ClaimsPrincipal user, NotificationsDb db)
    {
        var me = user.GetRequiredUserId();
        return Results.Ok(await db.Notifications.AsNoTracking()
            .Where(n => n.UserId == me)
            .OrderByDescending(n => n.CreatedAt).Take(50)
            .Select(n => ToDto(n)).ToListAsync());
    }

    private static async Task<IResult> GetAll(NotificationsDb db) =>
        Results.Ok(await db.Notifications.AsNoTracking()
            .OrderByDescending(n => n.CreatedAt).Take(200)
            .Select(n => ToDto(n)).ToListAsync());

    private static NotificationDto ToDto(Notification n) =>
        new(n.Id, n.Type, n.BookingId, n.UserEmail, n.ResourceName, n.LocationName, n.Start, n.End, n.CreatedAt);
}
