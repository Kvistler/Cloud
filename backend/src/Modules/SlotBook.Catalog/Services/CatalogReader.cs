using Microsoft.EntityFrameworkCore;
using SlotBook.Catalog.Data;
using SlotBook.Shared.Contracts;

namespace SlotBook.Catalog.Services;

/// <summary>In-process реалізація контракту для монолітної версії.</summary>
internal sealed class CatalogReader(CatalogDb db) : ICatalogReader
{
    public Task<ResourceInfo?> GetResourceAsync(Guid resourceId, CancellationToken ct = default) =>
        db.Resources.AsNoTracking()
            .Where(r => r.Id == resourceId)
            .Select(r => new ResourceInfo(
                r.Id, r.Name, r.IsActive,
                r.LocationId, r.Location!.Name, r.Location.TimeZoneId, r.Location.OpenFrom, r.Location.OpenTo))
            .FirstOrDefaultAsync(ct);
}
