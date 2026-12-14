using Microsoft.EntityFrameworkCore;

namespace SlotBook.Notifications.Data;

public sealed class NotificationsDb(DbContextOptions<NotificationsDb> options) : DbContext(options)
{
    public const string Schema = "notifications";

    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);
        b.Entity<Notification>(e =>
        {
            e.ToTable("notifications");
            e.Property(x => x.MessageId).HasMaxLength(64);
            e.Property(x => x.Type).HasMaxLength(32);
            e.Property(x => x.UserEmail).HasMaxLength(256);
            e.Property(x => x.ResourceName).HasMaxLength(100);
            e.Property(x => x.LocationName).HasMaxLength(100);
            e.HasIndex(x => x.MessageId).IsUnique();
            e.HasIndex(x => new { x.UserId, x.CreatedAt });
        });
    }
}
