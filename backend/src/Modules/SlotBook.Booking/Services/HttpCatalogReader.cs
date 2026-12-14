using System.Net;
using System.Net.Http.Json;
using SlotBook.Shared.Contracts;

namespace SlotBook.Booking.Services;

internal sealed class HttpCatalogReader(HttpClient http) : ICatalogReader
{
    public async Task<ResourceInfo?> GetResourceAsync(Guid resourceId, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"internal/resources/{resourceId}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ResourceInfo>(ct);
    }
}
