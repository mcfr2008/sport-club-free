using SportClub.Domain;
using SportClub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace SportClub.Infrastructure;

public class SportClubDbContext(DbContextOptions<SportClubDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<UserVenue> UserVenues => Set<UserVenue>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<Field> Fields => Set<Field>();
    public DbSet<FieldOpeningHour> FieldOpeningHours => Set<FieldOpeningHour>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<PriceRule> PriceRules => Set<PriceRule>();
    public DbSet<CancellationPolicy> CancellationPolicies => Set<CancellationPolicy>();
    public DbSet<Slot> Slots => Set<Slot>();
    public DbSet<SlotUnit> SlotUnits => Set<SlotUnit>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingPriceLine> BookingPriceLines => Set<BookingPriceLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
    }

    public sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcDateTimeConverter() : base(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc)) { }
    }

    public sealed class NullableUtcDateTimeConverter : ValueConverter<DateTime?, DateTime?>
    {
        public NullableUtcDateTimeConverter()
            : base(value => value, value => value == null ? null : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)) { }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes().ToList())
        {
            if (entityType.FindProperty("Id") is { } id && id.ClrType == typeof(Guid))
                modelBuilder.Entity(entityType.ClrType).Property("Id").ValueGeneratedNever();

            if (typeof(IVersioned).IsAssignableFrom(entityType.ClrType))
                modelBuilder.Entity(entityType.ClrType).Property(nameof(IVersioned.Version)).IsConcurrencyToken();

            foreach (var property in entityType.GetProperties())
            {
                var enumType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                if (!enumType.IsEnum) continue;
                var converterType = typeof(ScreamingSnakeEnumConverter<>).MakeGenericType(enumType);
                property.SetValueConverter((ValueConverter)Activator.CreateInstance(converterType)!);
            }
        }

        modelBuilder.Entity<User>(e =>
        {
            e.HasMany(u => u.Roles).WithOne().HasForeignKey(r => r.UserId);
            e.HasMany(u => u.Venues).WithOne().HasForeignKey(v => v.UserId);
        });
        modelBuilder.Entity<UserRole>().HasKey(r => new { r.UserId, r.Role });
        modelBuilder.Entity<UserVenue>().HasKey(v => new { v.UserId, v.VenueId });
        modelBuilder.Entity<UserVenue>().HasOne<Venue>().WithMany().HasForeignKey(v => v.VenueId);
        modelBuilder.Entity<RefreshToken>().HasOne<User>().WithMany().HasForeignKey(t => t.UserId);

        modelBuilder.Entity<Field>().HasMany(f => f.OpeningHours).WithOne().HasForeignKey(h => h.FieldId);
        modelBuilder.Entity<Field>().HasOne<Venue>().WithMany().HasForeignKey(f => f.VenueId);
        modelBuilder.Entity<Field>().HasOne<Field>().WithMany().HasForeignKey(f => f.ParentFieldId);
        modelBuilder.Entity<Holiday>().HasOne<Venue>().WithMany().HasForeignKey(h => h.VenueId);
        modelBuilder.Entity<PriceRule>().HasOne<Field>().WithMany().HasForeignKey(r => r.FieldId);
        modelBuilder.Entity<CancellationPolicy>().HasOne<Venue>().WithMany().HasForeignKey(p => p.VenueId);
        modelBuilder.Entity<Slot>().HasOne<Field>().WithMany().HasForeignKey(s => s.FieldId);
        modelBuilder.Entity<SlotUnit>().HasKey(u => new { u.FieldId, u.UnitStart });
        modelBuilder.Entity<SlotUnit>().HasOne<Slot>().WithMany().HasForeignKey(u => u.SlotId);
        modelBuilder.Entity<SlotUnit>().HasOne<Field>().WithMany().HasForeignKey(u => u.FieldId);
        modelBuilder.Entity<Booking>().HasMany(b => b.Lines).WithOne().HasForeignKey(l => l.BookingId);
        modelBuilder.Entity<Booking>().HasOne<Slot>().WithOne().HasForeignKey<Booking>(b => b.SlotId);
        modelBuilder.Entity<Booking>().HasOne<Venue>().WithMany().HasForeignKey(b => b.VenueId);
        modelBuilder.Entity<Booking>().HasOne<Field>().WithMany().HasForeignKey(b => b.FieldId);
        modelBuilder.Entity<Booking>().HasOne<User>().WithMany().HasForeignKey(b => b.CustomerId);
        modelBuilder.Entity<Booking>().HasOne<User>().WithMany().HasForeignKey(b => b.CheckedInBy);
        modelBuilder.Entity<Booking>().HasOne<User>().WithMany().HasForeignKey(b => b.CancelledBy);
        modelBuilder.Entity<Booking>().HasOne<Booking>().WithMany().HasForeignKey(b => b.RescheduledFromId);
        modelBuilder.Entity<BookingPriceLine>().HasOne<PriceRule>().WithMany().HasForeignKey(l => l.PriceRuleId);
        modelBuilder.Entity<Payment>().HasOne<Booking>().WithMany().HasForeignKey(p => p.BookingId);
        modelBuilder.Entity<Payment>().HasOne<User>().WithMany().HasForeignKey(p => p.PayerId);
        modelBuilder.Entity<Payment>().HasOne<User>().WithMany().HasForeignKey(p => p.ReceivedBy);
        modelBuilder.Entity<Refund>().HasOne<Payment>().WithMany().HasForeignKey(r => r.PaymentId);
        modelBuilder.Entity<Refund>().HasOne<User>().WithMany().HasForeignKey(r => r.RequestedBy);
        modelBuilder.Entity<Notification>().HasOne<User>().WithMany().HasForeignKey(n => n.UserId);

        modelBuilder.Entity<IdempotencyKey>().HasKey(k => new { k.UserId, k.IdemKey });
        modelBuilder.Entity<Notification>().Property(n => n.Payload).HasColumnType("json");
        modelBuilder.Entity<AuditLog>().Property(a => a.Changes).HasColumnType("json");
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified)) continue;
            if (entry.Entity is ITimestamped timestamped)
            {
                if (entry.State == EntityState.Added) timestamped.CreatedAt = now;
                timestamped.UpdatedAt = now;
            }
            if (entry.Entity is IVersioned versioned && entry.State == EntityState.Modified)
                versioned.Version++;
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
