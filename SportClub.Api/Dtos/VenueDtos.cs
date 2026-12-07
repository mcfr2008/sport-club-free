using System.ComponentModel.DataAnnotations;
using SportClub.Domain.Entities;

namespace SportClub.Api.Dtos;

public static class CodeRules
{
    // Stored upper-case (docs/ERD.md §0); "f7a" is accepted as "F7A".
    public const string Pattern = "^[A-Za-z0-9_-]{1,20}$";
}

// ------------------------------------------------------------------ venues

public class UpdateVenueRequest
{
    [Required, StringLength(150, MinimumLength = 1)]
    public string Name { get; set; } = "";

    [StringLength(500)]
    public string? Address { get; set; }

    [StringLength(20)]
    public string? Phone { get; set; }

    // A multiple of 30 (checked by the script's CHECK too).
    [Range(30, 480)]
    public int MinBookingMinutes { get; set; } = 60;

    [Range(1, 365)]
    public int MaxAdvanceDays { get; set; } = 30;

    // Bookings to pay at the venue a customer may make themselves, still to come; 0 = staff only (A37).
    [Range(0, 20)]
    public int CustomerPayAtVenueLimit { get; set; } = 1;

    // The public web's primary colour (A52): #RRGGBB that white text reads on (BrandColor); null =
    // the web's own blue. PUT replaces it as the rest: leaving it out takes the colour off.
    [StringLength(7)]
    public string? BrandColor { get; set; }
}

public class CreateVenueRequest : UpdateVenueRequest
{
    [Required, RegularExpression(CodeRules.Pattern)]
    public string Code { get; set; } = "";

    // IANA name, e.g. Asia/Bangkok.
    [Required, StringLength(50)]
    public string TimeZone { get; set; } = "Asia/Bangkok";
}

// LogoUrl (the public web's, A52) and AdminLogoUrl (the back office's, A54) are paths on the API
// ("/files/venues/..."), or null.
public record VenueResponse(
    Guid Id, string Code, string Name, string? Address, string? Phone, string TimeZone,
    int MinBookingMinutes, int MaxAdvanceDays, int CustomerPayAtVenueLimit,
    string? LogoUrl, string? BrandColor, string? AdminLogoUrl, bool IsActive, uint Version);

// ------------------------------------------------------------------ fields

public class FieldRequest
{
    // Create only: a field never moves to another venue.
    public Guid? VenueId { get; set; }

    public Guid? ParentFieldId { get; set; }

    [Required, RegularExpression(CodeRules.Pattern)]
    public string Code { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = "";

    [Required]
    public FieldType? FieldType { get; set; }

    [Required]
    public Surface? Surface { get; set; }

    public bool IsIndoor { get; set; }

    public int SortOrder { get; set; }
}

public class FieldQuery
{
    public Guid? VenueId { get; set; }
    public FieldType? FieldType { get; set; }
    public bool IncludeInactive { get; set; }
}

public record OpeningDay(int DayOfWeek, TimeOnly OpenTime, TimeOnly CloseTime, bool IsClosed);

public class OpeningHoursRequest
{
    // All seven days, 0 = Sunday ... 6 = Saturday.
    [Required]
    public List<OpeningDay> Days { get; set; } = [];
}

public record FieldResponse(
    Guid Id, Guid VenueId, Guid? ParentFieldId, IReadOnlyList<Guid> ChildFieldIds, string Code, string Name,
    FieldType FieldType, Sport Sport, Surface Surface, bool IsIndoor, int SortOrder, bool IsActive,
    IReadOnlyList<OpeningDay> OpeningHours, uint Version);

// ------------------------------------------------------------- price rules

public class PriceRuleRequest : IValidatableObject
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = "";

    [Required]
    public DayType? DayType { get; set; }

    // Local time; 00:00-00:00 is the whole day.
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    [Range(0, 1_000_000)]
    public decimal PricePerHour { get; set; }

    public int Priority { get; set; }

    [Required]
    public DateOnly? EffectiveFrom { get; set; }

    public DateOnly? EffectiveTo { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (decimal.Round(PricePerHour, 2) != PricePerHour)
        {
            yield return new ValidationResult("At most two decimals.", [nameof(PricePerHour)]);
        }
    }
}

public class UpdatePriceRuleRequest : PriceRuleRequest
{
    // Why the price changed: kept in the audit log (docs/ERD.md §3.5).
    [Required, StringLength(500, MinimumLength = 1)]
    public string Reason { get; set; } = "";
}

public record PriceRuleResponse(
    Guid Id, Guid FieldId, string Name, DayType DayType, TimeOnly StartTime, TimeOnly EndTime, decimal PricePerHour,
    int Priority, DateOnly EffectiveFrom, DateOnly? EffectiveTo, bool IsActive, uint Version);

// ------------------------------------------------- holidays and cancellation

public class HolidayRequest
{
    [Required]
    public DateOnly? Date { get; set; }

    [Required, StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = "";
}

public record HolidayResponse(Guid Id, DateOnly Date, string Name);

public record CancellationPolicyLine(
    [Range(0, 8760)] int MinHoursBefore,
    [Range(0, 100)] decimal RefundPercent,
    bool AllowReschedule);

public class CancellationPoliciesRequest
{
    // The whole set; a line with minHoursBefore 0 says what happens at the last minute.
    [Required]
    public List<CancellationPolicyLine> Lines { get; set; } = [];
}

public record CancellationPoliciesResponse(Guid VenueId, IReadOnlyList<CancellationPolicyLine> Lines, uint VenueVersion);
