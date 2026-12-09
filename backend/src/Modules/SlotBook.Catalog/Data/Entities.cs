namespace SlotBook.Catalog.Data;

public sealed class Location
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    /// <summary>IANA часовий пояс, напр. "Europe/Kyiv". Години роботи задаються в локальному часі локації.</summary>
    public string TimeZoneId { get; set; } = "Europe/Kyiv";
    public TimeOnly OpenFrom { get; set; } = new(8, 0);
    public TimeOnly OpenTo { get; set; } = new(20, 0);

    public List<Resource> Resources { get; set; } = new();
}

public enum ResourceType
{
    Desk,
    MeetingRoom,
}

public sealed class Resource
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LocationId { get; set; }
    public Location? Location { get; set; }

    public string Name { get; set; } = string.Empty;
    public ResourceType Type { get; set; }
    public int Capacity { get; set; } = 1;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
