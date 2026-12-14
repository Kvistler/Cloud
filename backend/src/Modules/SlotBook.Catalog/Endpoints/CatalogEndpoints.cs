using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using SlotBook.Catalog.Data;
using SlotBook.Shared.Auth;
using SlotBook.Shared.Contracts;
using SlotBook.Shared.Web;

namespace SlotBook.Catalog.Endpoints;

public sealed record LocationRequest(string Name, string? Address, string TimeZoneId, TimeOnly OpenFrom, TimeOnly OpenTo);
public sealed record ResourceRequest(string Name, ResourceType Type, int Capacity, string? Description, bool IsActive = true);

public sealed record ResourceDto(Guid Id, Guid LocationId, string Name, ResourceType Type, int Capacity, string? Description, bool IsActive);
public sealed record LocationDto(Guid Id, string Name, string Address, string TimeZoneId, TimeOnly OpenFrom, TimeOnly OpenTo, int ResourceCount);
public sealed record LocationDetailsDto(Guid Id, string Name, string Address, string TimeZoneId, TimeOnly OpenFrom, TimeOnly OpenTo, ResourceDto[] Resources);

public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var locations = app.MapGroup("/api/locations").WithTags("Catalog");
        locations.MapGet("/", GetLocations).AllowAnonymous();
        locations.MapGet("/{id:guid}", GetLocation).AllowAnonymous();
        locations.MapPost("/", CreateLocation).RequireAuthorization(Policies.AdminOnly);
        locations.MapPut("/{id:guid}", UpdateLocation).RequireAuthorization(Policies.AdminOnly);
        locations.MapDelete("/{id:guid}", DeleteLocation).RequireAuthorization(Policies.AdminOnly);
        locations.MapPost("/{id:guid}/resources", CreateResource).RequireAuthorization(Policies.AdminOnly);

        var resources = app.MapGroup("/api/resources").WithTags("Catalog");
        resources.MapGet("/{id:guid}", GetResource).AllowAnonymous();
        resources.MapPut("/{id:guid}", UpdateResource).RequireAuthorization(Policies.AdminOnly);
        resources.MapDelete("/{id:guid}", DeleteResource).RequireAuthorization(Policies.AdminOnly);

        app.MapGet("/internal/resources/{id:guid}", GetResourceInfo).ExcludeFromDescription();

        return app;
    }

    // ---------- Locations ----------

    private static async Task<IResult> GetLocations(CatalogDb db) =>
        Results.Ok(await db.Locations.AsNoTracking()
            .OrderBy(l => l.Name)
            .Select(l => new LocationDto(l.Id, l.Name, l.Address, l.TimeZoneId, l.OpenFrom, l.OpenTo,
                l.Resources.Count(r => r.IsActive)))
            .ToListAsync());

    private static async Task<IResult> GetLocation(Guid id, CatalogDb db)
    {
        var l = await db.Locations.AsNoTracking().Include(x => x.Resources).FirstOrDefaultAsync(x => x.Id == id);
        return l is null
            ? Results.NotFound()
            : Results.Ok(new LocationDetailsDto(l.Id, l.Name, l.Address, l.TimeZoneId, l.OpenFrom, l.OpenTo,
                l.Resources.OrderBy(r => r.Name).Select(ToDto).ToArray()));
    }

    private static async Task<IResult> CreateLocation(LocationRequest req, CatalogDb db)
    {
        var errors = Validate(req);
        if (errors.HasErrors) return Results.ValidationProblem(errors.ToDictionary());

        var location = new Location();
        Apply(location, req);
        db.Locations.Add(location);
        await db.SaveChangesAsync();
        return Results.Created($"/api/locations/{location.Id}",
            new LocationDto(location.Id, location.Name, location.Address, location.TimeZoneId, location.OpenFrom, location.OpenTo, 0));
    }

    private static async Task<IResult> UpdateLocation(Guid id, LocationRequest req, CatalogDb db)
    {
        var location = await db.Locations.FindAsync(id);
        if (location is null) return Results.NotFound();

        var errors = Validate(req);
        if (errors.HasErrors) return Results.ValidationProblem(errors.ToDictionary());

        Apply(location, req);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteLocation(Guid id, CatalogDb db)
    {
        var deleted = await db.Locations.Where(l => l.Id == id).ExecuteDeleteAsync();
        return deleted == 0 ? Results.NotFound() : Results.NoContent();
    }

    // ---------- Resources ----------

    private static async Task<IResult> GetResource(Guid id, CatalogDb db)
    {
        var r = await db.Resources.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return r is null ? Results.NotFound() : Results.Ok(ToDto(r));
    }

    private static async Task<IResult> CreateResource(Guid id, ResourceRequest req, CatalogDb db)
    {
        if (!await db.Locations.AnyAsync(l => l.Id == id)) return Results.NotFound();

        var errors = Validate(req);
        if (await db.Resources.AnyAsync(r => r.LocationId == id && r.Name == req.Name.Trim()))
            errors.Add("name", "Ресурс з такою назвою вже існує в цій локації.");
        if (errors.HasErrors) return Results.ValidationProblem(errors.ToDictionary());

        var resource = new Resource { LocationId = id };
        Apply(resource, req);
        db.Resources.Add(resource);
        await db.SaveChangesAsync();
        return Results.Created($"/api/resources/{resource.Id}", ToDto(resource));
    }

    private static async Task<IResult> UpdateResource(Guid id, ResourceRequest req, CatalogDb db)
    {
        var resource = await db.Resources.FindAsync(id);
        if (resource is null) return Results.NotFound();

        var errors = Validate(req);
        if (errors.HasErrors) return Results.ValidationProblem(errors.ToDictionary());

        Apply(resource, req);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteResource(Guid id, CatalogDb db)
    {
        var deleted = await db.Resources.Where(r => r.Id == id).ExecuteDeleteAsync();
        return deleted == 0 ? Results.NotFound() : Results.NoContent();
    }

    private static async Task<IResult> GetResourceInfo(Guid id, ICatalogReader reader, CancellationToken ct)
    {
        var info = await reader.GetResourceAsync(id, ct);
        return info is null ? Results.NotFound() : Results.Ok(info);
    }

    // ---------- helpers ----------

    private static ResourceDto ToDto(Resource r) =>
        new(r.Id, r.LocationId, r.Name, r.Type, r.Capacity, r.Description, r.IsActive);

    private static ValidationErrors Validate(LocationRequest req)
    {
        var errors = new ValidationErrors()
            .AddIf(string.IsNullOrWhiteSpace(req.Name), "name", "Вкажіть назву.")
            .AddIf(req.OpenFrom >= req.OpenTo, "openTo", "Час закриття має бути пізніше за час відкриття.")
            .AddIf(req.OpenFrom.Minute != 0 || req.OpenTo.Minute != 0, "openFrom", "Години роботи мають бути кратні годині.");
        try { TimeZoneInfo.FindSystemTimeZoneById(req.TimeZoneId ?? string.Empty); }
        catch (Exception) { errors.Add("timeZoneId", "Невідомий часовий пояс (очікується IANA, напр. Europe/Kyiv)."); }
        return errors;
    }

    private static ValidationErrors Validate(ResourceRequest req) =>
        new ValidationErrors()
            .AddIf(string.IsNullOrWhiteSpace(req.Name), "name", "Вкажіть назву.")
            .AddIf(req.Capacity is < 1 or > 100, "capacity", "Місткість має бути від 1 до 100.");

    private static void Apply(Location l, LocationRequest req)
    {
        l.Name = req.Name.Trim();
        l.Address = req.Address?.Trim() ?? string.Empty;
        l.TimeZoneId = req.TimeZoneId;
        l.OpenFrom = req.OpenFrom;
        l.OpenTo = req.OpenTo;
    }

    private static void Apply(Resource r, ResourceRequest req)
    {
        r.Name = req.Name.Trim();
        r.Type = req.Type;
        r.Capacity = req.Capacity;
        r.Description = req.Description?.Trim();
        r.IsActive = req.IsActive;
    }
}
