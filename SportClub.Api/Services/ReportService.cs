using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using SportClub.Domain.Entities;
using SportClub.Domain.Reports;
using SportClub.Domain.Scheduling;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

public class ReportService(SportClubDbContext db, VenueAccess access) : IReportService
{
    public const int MaxRevenueDays = 366;
    public const int MaxUtilizationDays = 92;

    private record Money(decimal Amount, DateTime At, Guid? FieldId);

    public async Task<RevenueReport> RevenueAsync(ReportQuery query)
    {
        var (venue, from, to, start, end) = await RangeAsync(query, MaxRevenueDays);
        var payments = await (
                from p in db.Payments.AsNoTracking()
                join b in db.Bookings on p.BookingId equals b.Id
                where b.VenueId == venue.Id && p.PaidAt >= start && p.PaidAt < end
                select new Money(p.Amount, p.PaidAt!.Value, b.FieldId))
            .ToListAsync();
        var refunds = await (
                from r in db.Refunds.AsNoTracking()
                join p in db.Payments on r.PaymentId equals p.Id
                join b in db.Bookings on p.BookingId equals b.Id
                where b.VenueId == venue.Id && r.Status == RefundStatus.Succeeded
                    && r.ProcessedAt >= start && r.ProcessedAt < end
                select new Money(r.Amount, r.ProcessedAt!.Value, b.FieldId))
            .ToListAsync();

        var groups = await GroupsAsync(query.GroupBy, venue, from, to);
        string KeyOf(Money m) => query.GroupBy == ReportGroupBy.Day
            ? DateKey(VenueClock.Today(m.At, venue.TimeZone))
            : m.FieldId?.ToString() ?? "";

        var rows = groups.Select(g =>
        {
            var paid = payments.Where(p => KeyOf(p) == g.Key).ToList();
            var gross = paid.Sum(p => p.Amount);
            var back = refunds.Where(r => KeyOf(r) == g.Key).Sum(r => r.Amount);
            return new RevenueRow(g.Key, g.Label, paid.Count, gross, back, gross - back);
        }).ToList();
        var total = new RevenueRow("TOTAL", "Total", rows.Sum(r => r.Payments), rows.Sum(r => r.Gross),
            rows.Sum(r => r.Refunds), rows.Sum(r => r.Net));
        return new RevenueReport(from, to, query.GroupBy, rows, total);
    }

    public async Task<UtilizationReport> UtilizationAsync(ReportQuery query)
    {
        var (venue, from, to, start, end) = await RangeAsync(query, MaxUtilizationDays);
        var fields = await db.Fields.AsNoTracking().Include(f => f.OpeningHours)
            .Where(f => f.VenueId == venue.Id && f.IsActive).OrderBy(f => f.SortOrder).ToListAsync();
        var fieldIds = fields.Select(f => f.Id).ToList();
        var units = await (
                from u in db.SlotUnits.AsNoTracking()
                join s in db.Slots on u.SlotId equals s.Id
                where fieldIds.Contains(u.FieldId) && u.UnitStart >= start && u.UnitStart < end && s.Status == SlotStatus.Active
                select new { u.FieldId, u.UnitStart, s.UsageType })
            .ToListAsync();
        var dates = Enumerable.Range(0, to.DayNumber - from.DayNumber + 1).Select(from.AddDays).ToList();
        var cells = (
                from f in fields
                from d in dates
                select new
                {
                    Field = f,
                    Date = d,
                    Open = ReportRules.OpenMinutes(DayWindow.Of(f.OpeningHours.FirstOrDefault(h => h.DayOfWeek == (int)d.DayOfWeek)))
                })
            .ToList();
        var used = units
            .GroupBy(u => (u.FieldId, Date: VenueClock.Today(u.UnitStart, venue.TimeZone), Booked: u.UsageType == UsageType.Booking))
            .ToDictionary(g => g.Key, g => g.Count() * TimeUnits.Minutes);

        var groups = await GroupsAsync(query.GroupBy, venue, from, to, fields);
        var rows = groups.Select(g =>
        {
            var mine = cells.Where(c => (query.GroupBy == ReportGroupBy.Day ? DateKey(c.Date) : c.Field.Id.ToString()) == g.Key).ToList();
            var open = mine.Sum(c => c.Open);
            var booked = mine.Sum(c => used.GetValueOrDefault((c.Field.Id, c.Date, true)));
            var blocked = mine.Sum(c => used.GetValueOrDefault((c.Field.Id, c.Date, false)));
            return new UtilizationRow(g.Key, g.Label, open, booked, blocked, ReportRules.Rate(booked, open));
        }).ToList();
        var (openTotal, bookedTotal, blockedTotal) =
            (rows.Sum(r => r.OpenMinutes), rows.Sum(r => r.BookedMinutes), rows.Sum(r => r.BlockedMinutes));
        return new UtilizationReport(from, to, query.GroupBy, rows,
            new UtilizationRow("TOTAL", "Total", openTotal, bookedTotal, blockedTotal, ReportRules.Rate(bookedTotal, openTotal)));
    }

    private async Task<(Venue Venue, DateOnly From, DateOnly To, DateTime Start, DateTime End)> RangeAsync(ReportQuery query, int maxDays)
    {
        var (from, to) = (query.From!.Value, query.To!.Value);
        if (!ReportRules.IsValidRange(from, to, maxDays)) throw Errors.ReportRangeInvalid(maxDays);
        var venue = await db.Venues.AsNoTracking().FirstOrDefaultAsync(v => v.Id == query.VenueId)
            ?? throw CommonErrors.NotFound("Venue");
        await access.EnsureStaffAtAsync(venue.Id);
        return (venue, from, to, VenueClock.DayInUtc(from, venue.TimeZone).Start, VenueClock.DayInUtc(to, venue.TimeZone).End);
    }

    private async Task<IReadOnlyList<(string Key, string Label)>> GroupsAsync(
        ReportGroupBy groupBy, Venue venue, DateOnly from, DateOnly to, IReadOnlyList<Field>? fields = null)
    {
        if (groupBy == ReportGroupBy.Day)
            return Enumerable.Range(0, to.DayNumber - from.DayNumber + 1)
                .Select(i => (DateKey(from.AddDays(i)), DateKey(from.AddDays(i)))).ToList();
        fields ??= await db.Fields.AsNoTracking().Where(f => f.VenueId == venue.Id)
            .OrderBy(f => f.SortOrder).ToListAsync();
        return fields.Select(f => (f.Id.ToString(), $"{f.Code} {f.Name}")).ToList();
    }

    private static string DateKey(DateOnly date) => date.ToString("yyyy-MM-dd");
}
