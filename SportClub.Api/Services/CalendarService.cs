using System.Text.Json;
using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using SportClub.Domain.Entities;
using SportClub.Domain.Scheduling;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

// docs/API.md §7: every use of the fields in one view, and closing a field for maintenance or an
// event. A block takes units like a booking does, so the same primary key keeps the two apart;
// what it would hit is reported, never moved (docs/SPEC.md §12 A8).
public class CalendarService : ICalendarService
{
    public const int MaxCalendarDays = 31;
    public const int MaxBlockDays = 31;

    private readonly SportClubDbContext _db;
    private readonly CurrentUser _caller;
    private readonly AuditWriter _audit;
    private readonly SlotConflicts _conflicts;
    private readonly VenueAccess _access;

    public CalendarService(SportClubDbContext db, CurrentUser caller, AuditWriter audit, SlotConflicts conflicts, VenueAccess access)
    {
        _access = access;
        _conflicts = conflicts;
        _db = db;
        _caller = caller;
        _audit = audit;
    }

    public async Task<CalendarResponse> GetAsync(CalendarQuery query)
    {
        var rangeStart = BookingPlanner.AsUtc(query.From!.Value);
        var rangeEnd = BookingPlanner.AsUtc(query.To!.Value);
        if (rangeEnd <= rangeStart || rangeEnd - rangeStart > TimeSpan.FromDays(MaxCalendarDays)) throw Errors.CalendarRangeInvalid(MaxCalendarDays);
        if (!await _db.Venues.AnyAsync(v => v.Id == query.VenueId)) throw CommonErrors.NotFound("Venue");
        await _access.EnsureStaffAtAsync(query.VenueId!.Value);

        var slots = from s in _db.Slots.AsNoTracking()
            join f in _db.Fields on s.FieldId equals f.Id
            where f.VenueId == query.VenueId && s.StartAt < rangeEnd && s.EndAt > rangeStart && s.Status != SlotStatus.Released
            select new { Slot = s, f.Code, f.SortOrder };
        if (query.FieldId is { } fieldId) slots = slots.Where(x => x.Slot.FieldId == fieldId);

        var rows = await (
                from x in slots
                join b in _db.Bookings on x.Slot.Id equals b.SlotId into bookings
                from b in bookings.DefaultIfEmpty()
                join u in _db.Users on (Guid?)b.CustomerId equals (Guid?)u.Id into users
                from u in users.DefaultIfEmpty()
                orderby x.Slot.StartAt, x.SortOrder
                select new { x.Slot, x.Code, BookingId = (Guid?)b.Id, BookingNo = (string?)b.BookingNo, Customer = (string?)u.DisplayName })
            .ToListAsync();

        return new CalendarResponse(rows.Select(r =>
                ToItem(r.Slot, r.Code, r.BookingId is { } id ? new CalendarRef("BOOKING", id) : null, EnumName(r.Slot.UsageType),
                    r.BookingNo != null ? $"{r.BookingNo} · {r.Customer}" : r.Slot.Title))
            .ToList());
    }

    // A dry run only reports; a save with anything in the way is refused with the same list.
    public async Task<BlockResponse> BlockAsync(Guid fieldId, BlockRequest request)
    {
        var now = DateTime.UtcNow;
        var startAt = BookingPlanner.AsUtc(request.StartAt!.Value);
        var endAt = BookingPlanner.AsUtc(request.EndAt!.Value);
        if (!TimeUnits.IsAligned(startAt) || !TimeUnits.IsAligned(endAt) || endAt <= startAt) throw Errors.SlotNotAligned();
        if (endAt <= now) throw Errors.BookingInPast();
        if (endAt - startAt > TimeSpan.FromDays(MaxBlockDays)) throw Errors.BlockTooLong(MaxBlockDays);

        var field = await _db.Fields.AsNoTracking().FirstOrDefaultAsync(f => f.Id == fieldId && f.IsActive)
            ?? throw CommonErrors.NotFound("Field");
        await _access.EnsureStaffAtAsync(field.VenueId);
        var venueFields = await _db.Fields.AsNoTracking().Where(f => f.VenueId == field.VenueId)
            .Select(f => new { f.Id, f.ParentFieldId }).ToListAsync();
        // The field and those inside it, as a booking of it would take; a booking of the parent
        // holds units of this field too, so it shows up as well.
        var fieldIds = FieldTree.SelfAndDescendants(field.Id, venueFields.Select(f => (f.Id, f.ParentFieldId)));

        if (request.DryRun) return new BlockResponse(await _conflicts.FindAsync(fieldIds, startAt, endAt, now), null);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        var conflicts = await _conflicts.FindAsync(fieldIds, startAt, endAt, now);
        if (conflicts.Count > 0) throw Errors.SlotUnavailable(conflicts);

        var slot = new Slot
        {
            FieldId = field.Id,
            StartAt = startAt,
            EndAt = endAt,
            UsageType = request.UsageType,
            Status = SlotStatus.Active,
            Title = request.Title.Trim(),
            CreatedBy = _caller.Id
        };
        _db.Slots.Add(slot);
        _db.SlotUnits.AddRange(fieldIds.SelectMany(id =>
            TimeUnits.Between(startAt, endAt).Select(unit => new SlotUnit { FieldId = id, UnitStart = unit, SlotId = slot.Id })));
        _audit.Record(slot, slot.Id, AuditAction.Created);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation("PRIMARY"))
        {
            // Taken between the check and the insert.
            throw Errors.SlotUnavailable();
        }
        await transaction.CommitAsync();

        return new BlockResponse([], ToItem(slot, field.Code, null, EnumName(slot.UsageType), slot.Title));
    }

    // The time goes back; the slot stays as history (RELEASED).
    public async Task UnblockAsync(Guid slotId)
    {
        var slot = await _db.Slots.FirstOrDefaultAsync(s => s.Id == slotId
            && (s.UsageType == UsageType.Maintenance || s.UsageType == UsageType.EventBlock)) ?? throw CommonErrors.NotFound("Block");
        await _access.EnsureStaffAtFieldAsync(slot.FieldId);
        if (slot.Status == SlotStatus.Released) return;

        await using var transaction = await _db.Database.BeginTransactionAsync();
        slot.Status = SlotStatus.Released;
        slot.ReleasedAt = DateTime.UtcNow;
        _audit.Record(slot, slot.Id, AuditAction.StatusChanged);
        await _db.SlotUnits.Where(u => u.SlotId == slot.Id).ExecuteDeleteAsync();
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    // ------------------------------------------------------------------ helpers

    private static CalendarItem ToItem(Slot s, string fieldCode, CalendarRef? reference, string color, string? title) =>
        new(s.Id, s.FieldId, fieldCode, s.StartAt, s.EndAt, s.UsageType, s.Status, title, color, reference, s.Version);

    private static string EnumName(Enum value) => JsonNamingPolicy.SnakeCaseUpper.ConvertName(value.ToString());
}
