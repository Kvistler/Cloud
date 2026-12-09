using Microsoft.EntityFrameworkCore;

namespace SlotBook.Catalog.Data;

public sealed class CatalogDb(DbContextOptions<CatalogDb> options) : DbContext(options)
{
    public const string Schema = "catalog";

    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Resource> Resources => Set<Resource>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);

        b.Entity<Location>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Address).HasMaxLength(200);
            e.Property(x => x.TimeZoneId).HasMaxLength(64).IsRequired();
            e.HasMany(x => x.Resources).WithOne(x => x.Location!).HasForeignKey(x => x.LocationId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Resource>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(32);
            e.HasIndex(x => new { x.LocationId, x.Name }).IsUnique();
        });
    }
}
