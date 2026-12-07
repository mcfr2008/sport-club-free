using System.Text.Json;
using SportClub.Domain.Entities;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

// The conflict checker (docs/SPEC.md §12 A8): what already holds time that a block or a match
// would take. It reports; nothing is moved.
public class SlotConflicts
{
    private readonly SportClubDbContext _db;

    public SlotConflicts(SportClubDbContext db)
    {
        _db = db;
    }

    // Whatever holds units of these fields in [startAt, endAt), once per slot.
    // exceptSlot: the slot being moved, which doesn't stand in its own way.
    public async Task<List<BlockConflict>> FindAsync(IReadOnlySet<Guid> fieldIds, DateTime startAt, DateTime endAt, DateTime now, Guid? exceptSlot = null)
    {
        var slotIds = _db.SlotUnits
            .Where(u => fieldIds.Contains(u.FieldId) && u.UnitStart >= startAt && u.UnitStart < endAt)
            .Select(u => u.SlotId).Distinct();
        var rows = await (
                from s in _db.Slots.AsNoTracking()
                where slotIds.Contains(s.Id) && s.Id != exceptSlot
                join b in _db.Bookings on s.Id equals b.SlotId into bookings
                from b in bookings.DefaultIfEmpty()
                join u in _db.Users on (Guid?)b.CustomerId equals (Guid?)u.Id into users
                from u in users.DefaultIfEmpty()
                orderby s.StartAt
                select new { s.Id, s.FieldId, s.StartAt, s.EndAt, s.UsageType, s.Title, BookingId = (Guid?)b.Id, BookingNo = (string?)b.BookingNo, Customer = (string?)u.DisplayName })
            .ToListAsync();
        return rows.Select(r => new BlockConflict(
                EnumName(r.UsageType), r.BookingId ?? r.Id, r.FieldId, r.StartAt, r.EndAt, r.BookingNo, r.Customer, r.Title))
            .ToList();
    }

    private static string EnumName(UsageType usage) => JsonNamingPolicy.SnakeCaseUpper.ConvertName(usage.ToString());
}
