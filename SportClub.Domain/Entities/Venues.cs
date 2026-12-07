namespace SportClub.Domain.Entities;

public enum Sport
{
    Football
}

public enum FieldType
{
    FiveASide,
    SevenASide,
    ElevenASide,
}

public enum Surface
{
    ArtificialTurf,
    NaturalGrass,
    FutsalCourt,
}

public enum DayType
{
    Weekday,
    Weekend,
    Holiday
}

public class Venue : IVersioned, ITimestamped
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string TimeZone { get; set; } = "Asia/Bangkok";
    public int MinBookingMinutes { get; set; } = 60;
    public int MaxAdvanceDays { get; set; } = 30;
    // Bookings to pay at the venue a customer may make themselves, still to come; 0 = staff only (A37).
    public int CustomerPayAtVenueLimit { get; set; } = 1;
    // The public web's logo (a file in the upload folder) and primary colour (#RRGGBB); null = the
    // web's own ball icon and blue (A52).
    public string? LogoFile { get; set; }
    // The back office's own logo and favicon (A54); null = LogoFile, then the ball.
    public string? AdminLogoFile { get; set; }
    public string? BrandColor { get; set; }
    public bool IsActive { get; set; } = true;
    public uint Version { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class Field : IVersioned, ITimestamped
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid VenueId { get; set; }
    public Guid? ParentFieldId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public FieldType FieldType { get; set; }
    public Surface Surface { get; set; }
    public bool IsIndoor { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public uint Version { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<FieldOpeningHour> OpeningHours { get; set; } = [];
}

public class FieldOpeningHour
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid FieldId { get; set; }
    public int DayOfWeek { get; set; }
    public TimeOnly OpenTime { get; set; }
    public TimeOnly CloseTime { get; set; }
    public bool IsClosed { get; set; }
}

public class Holiday
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid VenueId { get; set; }
    public DateOnly HolidayDate { get; set; }
    public string Name { get; set; } = "";
}

public class PriceRule : IVersioned, ITimestamped
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid FieldId { get; set; }
    public string Name { get; set; } = "";
    public DayType DayType { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public decimal PricePerHour { get; set; }
    public int Priority { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
    public uint Version { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CancellationPolicy
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid VenueId { get; set; }
    public int MinHoursBefore { get; set; }
    public decimal RefundPercent { get; set; }
    public bool AllowReschedule { get; set; } = true;
}
