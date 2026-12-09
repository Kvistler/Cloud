using Microsoft.EntityFrameworkCore;

namespace SlotBook.Booking.Data;

public sealed class BookingDb(DbContextOptions<BookingDb> options) : DbContext(options)
{
    public const string Schema = "booking";

    /// <summary>
    /// Обмеження PostgreSQL, яке не дозволяє двом активним броням одного ресурсу перетинатися в часі.
    /// Створюється в міграції через SQL (EXCLUDE USING gist), бо EF Core не має для нього API.
    /// </summary>
    public const string NoOverlapConstraint = "ex_bookings_no_overlap";

    public DbSet<BookingEntity> Bookings => Set<BookingEntity>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.HasPostgresExtension("btree_gist");

        b.Entity<BookingEntity>(e =>
        {
            e.ToTable("bookings");
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.UserEmail).HasMaxLength(256);
            e.Property(x => x.ResourceName).HasMaxLength(100);
            e.Property(x => x.LocationName).HasMaxLength(100);
            e.Property(x => x.Note).HasMaxLength(300);
            e.HasIndex(x => new { x.ResourceId, x.Start });
            e.HasIndex(x => new { x.UserId, x.Start });
            e.ToTable(t => t.HasCheckConstraint("ck_bookings_end_after_start", "\"End\" > \"Start\""));
        });
    }
}
