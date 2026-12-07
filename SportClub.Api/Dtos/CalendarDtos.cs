using System.ComponentModel.DataAnnotations;
using SportClub.Domain.Entities;

namespace SportClub.Api.Dtos;

public class CalendarQuery
{
    [Required]
    public Guid? VenueId { get; set; }

    // Slots overlapping [from, to), UTC.
    [Required]
    public DateTime? From { get; set; }

    [Required]
    public DateTime? To { get; set; }

    public Guid? FieldId { get; set; }
}

// What a calendar entry stands for, for the client to open it: a booking now, a match later.
public record CalendarRef(string Type, Guid Id);

// Color: a color group (BOOKING, MATCH, EVENT_BLOCK, MAINTENANCE); the client picks the colors.
public record CalendarItem(
    Guid SlotId, Guid FieldId, string FieldCode, DateTime StartAt, DateTime EndAt, UsageType UsageType, SlotStatus Status,
    string? Title, string Color, CalendarRef? Ref, uint Version);

public record CalendarResponse(IReadOnlyList<CalendarItem> Items);

public class BlockRequest
{
    [AllowedValues(UsageType.Maintenance, UsageType.EventBlock)]
    public UsageType UsageType { get; set; } = UsageType.Maintenance;

    [Required]
    public DateTime? StartAt { get; set; }

    [Required]
    public DateTime? EndAt { get; set; }

    [Required, StringLength(150, MinimumLength = 1)]
    public string Title { get; set; } = "";

    // True (the default): only report what the block would hit. False: save it.
    public bool DryRun { get; set; } = true;
}

// What a block would hit. Type: the usage (BOOKING, MATCH, ...). Id: the booking's for a booking,
// else the slot's.
public record BlockConflict(
    string Type, Guid Id, Guid FieldId, DateTime StartAt, DateTime EndAt, string? BookingNo, string? CustomerName, string? Title);

// Block: the saved block, null on a dry run.
public record BlockResponse(IReadOnlyList<BlockConflict> Conflicts, CalendarItem? Block);
