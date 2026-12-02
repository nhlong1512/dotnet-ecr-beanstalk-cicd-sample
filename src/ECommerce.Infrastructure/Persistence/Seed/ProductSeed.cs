namespace ECommerce.Infrastructure.Persistence.Seed;

/// <summary>
/// Initial products inserted by the InitialCreate migration.
/// Ids and dates are fixed because EF Core compares seed data between migrations;
/// a value that changes on every run (Guid.NewGuid, DateTime.UtcNow) would create a new migration each time.
/// </summary>
internal static class ProductSeed
{
    private static readonly DateTime SeededAtUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    // Anonymous objects because Product has private setters; EF maps them to the columns by name.
    public static readonly object[] Data =
    [
        new
        {
            Id = Guid.Parse("8f6b2c1e-1a01-4c3a-9b10-000000000001"),
            Name = "Wireless Mouse",
            Description = "Ergonomic 2.4 GHz wireless mouse with silent clicks.",
            ImageUrl = "https://picsum.photos/seed/mouse/600/400",
            Price = 19.99m,
            CreatedAtUtc = SeededAtUtc,
            UpdatedAtUtc = (DateTime?)null,
            IsDeleted = false,
            DeletedAtUtc = (DateTime?)null
        },
        new
        {
            Id = Guid.Parse("8f6b2c1e-1a01-4c3a-9b10-000000000002"),
            Name = "Mechanical Keyboard",
            Description = "Tenkeyless mechanical keyboard with brown switches.",
            ImageUrl = "https://picsum.photos/seed/keyboard/600/400",
            Price = 79.50m,
            CreatedAtUtc = SeededAtUtc,
            UpdatedAtUtc = (DateTime?)null,
            IsDeleted = false,
            DeletedAtUtc = (DateTime?)null
        },
        new
        {
            Id = Guid.Parse("8f6b2c1e-1a01-4c3a-9b10-000000000003"),
            Name = "USB-C Hub",
            Description = "7-in-1 USB-C hub with HDMI, SD card reader and 100 W pass-through charging.",
            ImageUrl = "https://picsum.photos/seed/hub/600/400",
            Price = 34.90m,
            CreatedAtUtc = SeededAtUtc,
            UpdatedAtUtc = (DateTime?)null,
            IsDeleted = false,
            DeletedAtUtc = (DateTime?)null
        },
        new
        {
            Id = Guid.Parse("8f6b2c1e-1a01-4c3a-9b10-000000000004"),
            Name = "27-inch Monitor",
            Description = "27-inch QHD IPS monitor, 75 Hz.",
            ImageUrl = "https://picsum.photos/seed/monitor/600/400",
            Price = 229.00m,
            CreatedAtUtc = SeededAtUtc,
            UpdatedAtUtc = (DateTime?)null,
            IsDeleted = false,
            DeletedAtUtc = (DateTime?)null
        },
        new
        {
            Id = Guid.Parse("8f6b2c1e-1a01-4c3a-9b10-000000000005"),
            Name = "Laptop Stand",
            Description = (string?)null,
            ImageUrl = "https://picsum.photos/seed/stand/600/400",
            Price = 25.00m,
            CreatedAtUtc = SeededAtUtc,
            UpdatedAtUtc = (DateTime?)null,
            IsDeleted = false,
            DeletedAtUtc = (DateTime?)null
        }
    ];
}
