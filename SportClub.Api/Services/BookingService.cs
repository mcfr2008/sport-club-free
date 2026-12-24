using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using SportClub.Domain.Bookings;
using SportClub.Domain.Entities;
using SportClub.Domain.Payments;
using SportClub.Domain.Scheduling;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

public class BookingService : IBookingService
{
    private readonly SportClubDbContext _db;
    private readonly CurrentUser _caller;
    private readonly BookingPlanner _planner;
    private readonly AuditWriter _audit;
    private readonly NotificationWriter _notifications;
    private readonly PaymentLedger _ledger;
    private readonly BookingFactory _factory;
    private readonly VenueAccess _access;

    public BookingService(SportClubDbContext db, CurrentUser caller, BookingPlanner planner,
        AuditWriter audit, NotificationWriter notifications, PaymentLedger ledger, BookingFactory factory, VenueAccess access)
    {
        _access = access;
        _factory = factory;
        _db = db;
        _caller = caller;
        _planner = planner;
        _audit = audit;
        _notifications = notifications;
        _ledger = ledger;
    }

    // A customer booking to pay at the venue themselves (A37): the venue allows it, and they have
    // fewer than its limit of such bookings still to come that they made themselves (the slot's
    // maker: bookings staff made for them don't count).
    private async Task EnsurePayAtVenueAllowedAsync(Venue venue, Guid customerId, DateTime now)
    {
        var made = await _db.Bookings.CountAsync(b =>
            b.CustomerId == customerId && b.VenueId == venue.Id && b.Status == BookingStatus.Confirmed && b.StartAt > now
            && _db.Slots.Any(s => s.Id == b.SlotId && s.CreatedBy == customerId));
        if (made >= venue.CustomerPayAtVenueLimit) throw Errors.PayAtVenueLimit(venue.CustomerPayAtVenueLimit);
    }

    // docs/API.md §5 "POST /bookings": all in one transaction, and the primary key of slot_units
    // is what decides between two people taking the same time (docs/ERD.md §2).
    public async Task<BookingResponse> CreateAsync(CreateBookingRequest request)
    {
        var now = DateTime.UtcNow;
        var plan = await _planner.PlanAsync(request.FieldId!.Value, request.StartAt!.Value, request.EndAt!.Value, now);
        var staff = await _access.IsStaffAtAsync(plan.Venue.Id);
        var customerId = await CustomerForAsync(request.CustomerId, staff);
        var customerLimits = !staff;
        if (customerLimits && plan.Venue.CustomerPayAtVenueLimit == 0)
        {
            throw Errors.PayAtVenueStaffOnly();
        }

        // The locks come before any plain read: MySQL's REPEATABLE READ fixes what the transaction
        // sees at its first plain read, so counting after a lock taken later would still miss the
        // booking that was waited for. The customer's row lines up their bookings made at the same
        // time (the limit below), the code's row those taking its last use.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM users WHERE id = {customerId} FOR UPDATE");
        if (customerLimits) await EnsurePayAtVenueAllowedAsync(plan.Venue, customerId, now);
        var booking = _factory.AddBooking(plan, customerId, request.Note?.Trim());
        _notifications.BookingConfirmed(booking, now);
        _audit.Record(booking, booking.Id, AuditAction.Created);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation("PRIMARY"))
        {
            throw Errors.SlotUnavailable();
        }
        await transaction.CommitAsync();

        return await GetAsync(booking.Id);
    }

    public async Task<PagedResult<BookingListItem>> ListAsync(BookingQuery query)
    {
        var bookings = _db.Bookings.AsNoTracking();
        if (!_access.IsStaffAnywhere)
        {
            var me = _caller.Id;
            bookings = bookings.Where(b => b.CustomerId == me);
        }
        else
        {
            // Staff (A65): the bookings of their venues, and their own anywhere.
            if (await _access.VenueListAsync() is { } venues)
            {
                var me = _caller.Id;
                bookings = bookings.Where(b => venues.Contains(b.VenueId) || b.CustomerId == me);
            }
            if (query.CustomerId is { } customerId) bookings = bookings.Where(b => b.CustomerId == customerId);
        }
        if (query.Status is { } status) bookings = bookings.Where(b => b.Status == status);
        if (query.FieldId is { } fieldId) bookings = bookings.Where(b => b.FieldId == fieldId);
        if (query.VenueId is { } venueId) bookings = bookings.Where(b => b.VenueId == venueId);
        if (query.From is { } from) bookings = bookings.Where(b => b.StartAt >= BookingPlanner.AsUtc(from));
        if (query.To is { } to) bookings = bookings.Where(b => b.StartAt < BookingPlanner.AsUtc(to));

        var total = await bookings.CountAsync();
        var page = await (
                from b in bookings
                join f in _db.Fields on b.FieldId equals f.Id
                join u in _db.Users on b.CustomerId equals u.Id
                orderby b.StartAt descending
                select new BookingListItem(b.Id, b.BookingNo, b.Status, new FieldSummary(f.Id, f.Code, f.Name, f.VenueId), u.DisplayName,
                    b.StartAt, b.EndAt, b.TotalAmount, b.PaidAmount, b.CancelReason, b.Version))
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        return new PagedResult<BookingListItem> { Items = page, Page = query.Page, PageSize = query.PageSize, TotalCount = total };
    }

    public async Task<BookingResponse> GetAsync(Guid id) => await ToResponseAsync(await LoadVisibleAsync(id));

    public async Task<BookingResponse> GetByNoAsync(string bookingNo)
    {
        var booking = await _db.Bookings.AsNoTracking().Include(b => b.Lines)
            .FirstOrDefaultAsync(b => b.BookingNo == bookingNo.Trim().ToUpper()) ?? throw CommonErrors.NotFound("Booking");
        if (!await _access.IsStaffAtAsync(booking.VenueId)) throw CommonErrors.NotFound("Booking");
        return await ToResponseAsync(booking);
    }

    public async Task<CancelPreviewResponse> CancelPreviewAsync(Guid id, CancelReason reason)
    {
        var booking = await LoadVisibleAsync(id);
        var now = DateTime.UtcNow;
        var (allowed, percent) = await CancelTermsAsync(booking, reason, now);
        return new CancelPreviewResponse(
            Math.Round(await PolicyHoursAsync(booking, now), 1), percent, booking.PaidAmount,
            BookingRules.CancelRefund(booking.PaidAmount, booking.TotalAmount, percent, reason), allowed);
    }

    public async Task<CancelBookingResponse> CancelAsync(Guid id, CancelBookingRequest request, uint expectedVersion)
    {
        var booking = await LoadVisibleAsync(id, tracking: true);
        RowVersion.Ensure(booking.Version, expectedVersion);
        EnsureCanMove(booking, BookingStatus.Cancelled);
        if (request.Reason == CancelReason.Rescheduled || request.Reason != CancelReason.CustomerRequest && !await _access.IsStaffAtAsync(booking.VenueId))
        {
            throw Errors.CancelReasonNotAllowed(request.Reason);
        }

        var now = DateTime.UtcNow;
        var (allowed, percent) = await CancelTermsAsync(booking, request.Reason, now);
        if (!allowed) throw Errors.CancellationNotAllowed();

        var refundAmount = BookingRules.CancelRefund(booking.PaidAmount, booking.TotalAmount, percent, request.Reason);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = now;
        booking.CancelledBy = _caller.Id;
        booking.CancelReason = request.Reason;
        if (!string.IsNullOrWhiteSpace(request.Note)) booking.Note = request.Note.Trim();
        _audit.Record(booking, booking.Id, AuditAction.StatusChanged, request.Note?.Trim());
        await _notifications.BookingCancelledAsync(booking, now);
        await _ledger.QueueRefundsAsync(booking, refundAmount, percent, PaymentRules.RefundReasonFor(request.Reason), _caller.Id);
        await _db.SaveChangesAsync();
        await SlotRelease.ReleaseAsync(_db, booking.SlotId, now);
        await transaction.CommitAsync();

        return new CancelBookingResponse(await GetAsync(id), percent, refundAmount);
    }

    // docs/API.md §5: a new booking for the new time, the old one CANCELLED (RESCHEDULED), all in
    // one transaction. The old time is given back first, so the new one may overlap it; if the new
    // time is taken, the rollback gives the old one back. The payments move with the money.
    public async Task<RescheduleResponse> RescheduleAsync(Guid id, RescheduleRequest request, uint expectedVersion)
    {
        var old = await LoadVisibleAsync(id, tracking: true);
        RowVersion.Ensure(old.Version, expectedVersion);
        var now = DateTime.UtcNow;
        if (!await CanRescheduleAsync(old, now)) throw Errors.RescheduleNotAllowed();

        var plan = await _planner.PlanAsync(request.FieldId!.Value, request.StartAt!.Value, request.EndAt!.Value, now);
        if (plan.Venue.Id != old.VenueId) throw Errors.RescheduleOtherVenue();
        var policyPercent = await ReschedulePercentAsync(old, now);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        old.Status = BookingStatus.Cancelled;
        old.CancelledAt = now;
        old.CancelledBy = _caller.Id;
        old.CancelReason = CancelReason.Rescheduled;
        await SlotRelease.ReleaseAsync(_db, old.SlotId, now);

        // Confirmed straight away: the customer had a confirmed booking. Costs more: what is above
        // the amount required is paid at the venue (below it, staff took the move on themselves). Costs less than was paid: the difference goes back below, at the
        // policy's percent (what is kept stays paid on the new booking).
        var booking = _factory.AddBooking(plan, old.CustomerId, old.Note);
        booking.PaidAmount = old.PaidAmount;
        booking.RescheduledFromId = old.Id;
        old.PaidAmount = 0;
        _audit.Record(old, old.Id, AuditAction.StatusChanged);
        _audit.Record(booking, booking.Id, AuditAction.Created);
        await _notifications.BookingRescheduledAsync(old, booking, now);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation("PRIMARY"))
        {
            throw Errors.SlotUnavailable();
        }

        await _db.Payments.Where(p => p.BookingId == old.Id).ExecuteUpdateAsync(s => s
            .SetProperty(p => p.BookingId, booking.Id)
            .SetProperty(p => p.Version, p => p.Version + 1)
            .SetProperty(p => p.UpdatedAt, now));
        var refundAmount = BookingRules.RescheduleRefund(booking.PaidAmount, booking.TotalAmount, policyPercent);
        if (refundAmount > 0)
        {
            var percent = Math.Round(refundAmount / booking.PaidAmount * 100m, 2, MidpointRounding.AwayFromZero);
            await _ledger.QueueRefundsAsync(booking, refundAmount, percent, RefundReason.Reschedule, _caller.Id);
            await _db.SaveChangesAsync();
        }
        await transaction.CommitAsync();

        var response = await GetAsync(booking.Id);
        return new RescheduleResponse(response, refundAmount, PaymentRules.Balance(response.TotalAmount, response.PaidAmount));
    }

    // What moving would do, before the customer chooses: whether it may move and, for a new time,
    // the price, the refund or what is left to pay, as RescheduleAsync works them out.
    public async Task<ReschedulePreviewResponse> ReschedulePreviewAsync(Guid id, ReschedulePreviewQuery query)
    {
        var old = await LoadVisibleAsync(id);
        var now = DateTime.UtcNow;
        var allowed = await CanRescheduleAsync(old, now);
        if (query is not { FieldId: { } fieldId, StartAt: { } startAt, EndAt: { } endAt }) return new ReschedulePreviewResponse(allowed, old.PaidAmount, null);

        var plan = await _planner.PlanAsync(fieldId, startAt, endAt, now);
        if (plan.Venue.Id != old.VenueId) throw Errors.RescheduleOtherVenue();
        var total = plan.Quote.Total;
        var taken = await _planner.IsTakenAsync(plan, now, old.SlotId);
        var refund = BookingRules.RescheduleRefund(old.PaidAmount, total, await ReschedulePercentAsync(old, now));
        return new ReschedulePreviewResponse(allowed, old.PaidAmount, new RescheduleQuoteResponse(
            fieldId, plan.Units[0], plan.Units[^1] + TimeUnits.Length, !taken,
            plan.Quote.Lines.Select(AvailabilityService.ToResponse).ToList(), total,
            refund, PaymentRules.Balance(total, old.PaidAmount), 0));
    }

    public async Task<CheckInQrResponse> GetCheckInQrAsync(Guid id)
    {
        var booking = await LoadVisibleAsync(id);
        if (booking.Status != BookingStatus.Confirmed || booking.CheckInCode == null)
        {
            throw Errors.InvalidStatusTransition(booking.Status, BookingStatus.Completed);
        }
        return new CheckInQrResponse(booking.Id, booking.BookingNo, booking.CheckInCode);
    }

    // At the counter, with the code from the customer's QR (docs/API.md §5).
    public async Task<CheckInResponse> CheckInAsync(CheckInRequest request)
    {
        var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.CheckInCode == request.CheckInCode.Trim())
            ?? throw Errors.CheckInCodeInvalid();
        await _access.EnsureStaffAtAsync(booking.VenueId);
        EnsureCanMove(booking, BookingStatus.Completed);

        var now = DateTime.UtcNow;
        if (now < booking.StartAt - BookingRules.CheckInOpensBefore) throw Errors.CheckInTooEarly((int)BookingRules.CheckInOpensBefore.TotalMinutes);
        if (now >= booking.EndAt) throw Errors.CheckInTooLate();

        booking.Status = BookingStatus.Completed;
        booking.CheckedInAt = now;
        booking.CheckedInBy = _caller.Id;
        _audit.Record(booking, booking.Id, AuditAction.StatusChanged);
        await _db.SaveChangesAsync();

        return new CheckInResponse(booking.Id, booking.BookingNo, booking.Status, Math.Max(0, booking.TotalAmount - booking.PaidAmount));
    }

    // The time stays taken: it was the customer's, and it can't be sold any more once it has started.
    public async Task<BookingResponse> MarkNoShowAsync(Guid id, uint expectedVersion)
    {
        var booking = await LoadVisibleAsync(id, tracking: true);
        // Seeing it is not enough: staff also see bookings of their own at other branches.
        await _access.EnsureStaffAtAsync(booking.VenueId);
        RowVersion.Ensure(booking.Version, expectedVersion);
        EnsureCanMove(booking, BookingStatus.NoShow);
        if (DateTime.UtcNow < booking.StartAt) throw Errors.NoShowTooEarly();

        booking.Status = BookingStatus.NoShow;
        _audit.Record(booking, booking.Id, AuditAction.StatusChanged);
        await _db.SaveChangesAsync();
        return await GetAsync(id);
    }

    // Recorded by mistake: as it was before, so it can be checked in while its time lasts. Its time was
    // never given away, so nothing can be in the way.
    public async Task<BookingResponse> UndoNoShowAsync(Guid id, uint expectedVersion)
    {
        var booking = await LoadVisibleAsync(id, tracking: true);
        await _access.EnsureStaffAtAsync(booking.VenueId);
        RowVersion.Ensure(booking.Version, expectedVersion);
        if (booking.Status != BookingStatus.NoShow) throw Errors.InvalidStatusTransition(booking.Status, BookingStatus.Confirmed);

        booking.Status = BookingStatus.Confirmed;
        _audit.Record(booking, booking.Id, AuditAction.StatusChanged);
        await _db.SaveChangesAsync();
        return await GetAsync(id);
    }

    // ------------------------------------------------------------------ helpers

    private async Task<(bool Allowed, decimal RefundPercent)> CancelTermsAsync(Booking booking, CancelReason reason, DateTime now)
    {
        var movable = BookingRules.CanMove(booking.Status, BookingStatus.Cancelled);
        var inTime = await _access.IsStaffAtAsync(booking.VenueId) ? now < booking.EndAt : now < booking.StartAt;
        var policies = await _db.CancellationPolicies.AsNoTracking().Where(p => p.VenueId == booking.VenueId).ToListAsync();
        var percent = BookingRules.RefundPercent(policies, await PolicyHoursAsync(booking, now), reason);
        return (movable && inTime, percent);
    }

    // What of the difference a move to a cheaper time gives back: staff move for any reason, so
    // all of it; a customer, the cancellation policy's percent.
    private async Task<decimal> ReschedulePercentAsync(Booking booking, DateTime now)
    {
        if (await _access.IsStaffAtAsync(booking.VenueId)) return 100m;
        var policies = await _db.CancellationPolicies.AsNoTracking().Where(p => p.VenueId == booking.VenueId).ToListAsync();
        return BookingRules.RefundPercent(policies, await PolicyHoursAsync(booking, now), CancelReason.CustomerRequest);
    }

    // The policy counts the hours to the earliest start of the booking and those it was moved
    // from (A46): moving a booking away first must not turn a 50% refund into a full one.
    private async Task<double> PolicyHoursAsync(Booking booking, DateTime now)
    {
        var earliest = booking.StartAt;
        for (var previousId = booking.RescheduledFromId; previousId != null;)
        {
            var previous = await _db.Bookings.AsNoTracking().Where(b => b.Id == previousId)
                .Select(b => new { b.StartAt, b.RescheduledFromId }).FirstAsync();
            if (previous.StartAt < earliest) earliest = previous.StartAt;
            previousId = previous.RescheduledFromId;
        }
        return (earliest - now).TotalHours;
    }

    // Confirmed and not begun; a customer also within the policy (allowReschedule). Staff move it
    // whatever the policy says, as they cancel for any reason.
    private async Task<bool> CanRescheduleAsync(Booking booking, DateTime now)
    {
        if (booking.Status != BookingStatus.Confirmed || now >= booking.StartAt) return false;
        if (await _access.IsStaffAtAsync(booking.VenueId)) return true;
        var policies = await _db.CancellationPolicies.AsNoTracking().Where(p => p.VenueId == booking.VenueId).ToListAsync();
        return BookingRules.CanReschedule(policies, await PolicyHoursAsync(booking, now));
    }

    private static void EnsureCanMove(Booking booking, BookingStatus target)
    {
        if (!BookingRules.CanMove(booking.Status, target)) throw Errors.InvalidStatusTransition(booking.Status, target);
    }

    private async Task<Guid> CustomerForAsync(Guid? customerId, bool staff)
    {
        if (customerId == null || customerId == _caller.Id) return _caller.Id;
        if (!staff) throw CommonErrors.ForbiddenError();
        if (!await _db.Users.AnyAsync(u => u.Id == customerId && u.IsActive)) throw CommonErrors.NotFound("Customer");
        return customerId.Value;
    }

    // A customer sees only their own bookings: someone else's is "not found", not "forbidden",
    // so ids can't be probed.
    private async Task<Booking> LoadVisibleAsync(Guid id, bool tracking = false)
    {
        var bookings = tracking ? _db.Bookings : _db.Bookings.AsNoTracking();
        var booking = await bookings.Include(b => b.Lines).FirstOrDefaultAsync(b => b.Id == id);
        if (booking == null || booking.CustomerId != _caller.Id && !await _access.IsStaffAtAsync(booking.VenueId)) throw CommonErrors.NotFound("Booking");
        return booking;
    }

    private async Task<BookingResponse> ToResponseAsync(Booking b)
    {
        var field = await _db.Fields.AsNoTracking().Where(f => f.Id == b.FieldId).Select(f => new FieldSummary(f.Id, f.Code, f.Name, f.VenueId)).FirstAsync();
        var customer = await _db.Users.AsNoTracking().Where(u => u.Id == b.CustomerId)
            .Select(u => new CustomerSummary(u.Id, u.DisplayName, u.Phone)).FirstAsync();
        return new BookingResponse(
            b.Id, b.BookingNo, b.Status, field, customer, b.StartAt, b.EndAt, b.TotalAmount,
            b.PaidAmount, b.CheckedInAt, b.CancelledAt, b.CancelReason, b.Note, b.RescheduledFromId,
            b.Lines.OrderBy(l => l.StartAt).Select(l => new PriceLineResponse(l.Description, l.StartAt, l.EndAt, l.UnitPrice, l.Amount)).ToList(),
            b.CreatedAt, b.Version);
    }

}
