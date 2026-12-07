using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using SportClub.Domain.Entities;
using SportClub.Domain.Venues;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

public class VenueService : IVenueService
{
    // A new venue starts with docs/SPEC.md §12 A7, which an admin can change.
    private static readonly CancellationPolicyLine[] DefaultPolicies =
    [
        new(48, 100m, true),
        new(24, 50m, true),
        new(0, 0m, false)
    ];

    private const string LogoFolder = "venues";

    private readonly SportClubDbContext _db;
    private readonly AuditWriter _audit;
    private readonly UploadStore _uploads;
    private readonly VenueAccess _access;

    public VenueService(SportClubDbContext db, AuditWriter audit, UploadStore uploads, VenueAccess access)
    {
        _access = access;
        _db = db;
        _audit = audit;
        _uploads = uploads;
    }

    // Open to anyone; staff (the back office's venue picker) get the venues they work at (A65; an
    // OWNER every one). Closed venues (A68) only for an OWNER who asks (the page of branches).
    public async Task<IReadOnlyList<VenueResponse>> ListAsync(bool includeClosed = false)
    {
        var venues = _db.Venues.AsNoTracking();
        if (!(includeClosed && _access.IsOwner)) venues = venues.Where(v => v.IsActive);
        if (_access.IsStaffAnywhere && await _access.VenueListAsync() is { } mine) venues = venues.Where(v => mine.Contains(v.Id));
        return (await venues.OrderBy(v => v.Code).ToListAsync()).Select(ToResponse).ToList();
    }

    // Open to anyone (customers read the settings before booking).
    public async Task<VenueResponse> GetAsync(Guid id) =>
        ToResponse(await _db.Venues.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id) ?? throw CommonErrors.NotFound("Venue"));

    public async Task<VenueResponse> CreateAsync(CreateVenueRequest request)
    {
        var code = request.Code.ToUpperInvariant();
        if (await _db.Venues.AnyAsync(v => v.Code == code)) throw Errors.CodeAlreadyExists(code);
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(request.TimeZone, out _))
        {
            throw CommonErrors.Create(CommonErrors.ValidationFailed, ("field", "timeZone"));
        }

        var venue = new Venue { Code = code, TimeZone = request.TimeZone };
        Apply(venue, request);
        _db.Venues.Add(venue);
        _db.CancellationPolicies.AddRange(DefaultPolicies.Select(p => ToRow(venue.Id, p)));
        _audit.Record(venue, venue.Id, AuditAction.Created);
        await SaveAsync(code);
        return ToResponse(venue);
    }

    public async Task<VenueResponse> UpdateAsync(Guid id, UpdateVenueRequest request, uint expectedVersion)
    {
        var venue = await LoadAsync(id);
        RowVersion.Ensure(venue.Version, expectedVersion);
        Apply(venue, request);
        _audit.Record(venue, venue.Id, AuditAction.Updated);
        await _db.SaveChangesAsync();
        return ToResponse(venue);
    }

    // The public web's logo (A52) or the back office's (admin, A54). The old file goes once the row
    // points at the new one.
    public async Task<VenueResponse> SetLogoAsync(Guid id, IFormFile? file, uint expectedVersion, bool admin = false)
    {
        var venue = await LoadAsync(id);
        RowVersion.Ensure(venue.Version, expectedVersion);
        var old = LogoOf(venue, admin);
        var saved = await _uploads.SaveLogoAsync(LogoFolder, file);
        SetLogoOf(venue, admin, saved);
        _audit.Record(venue, venue.Id, AuditAction.Updated);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch
        {
            _uploads.Delete(saved);
            throw;
        }
        _uploads.Delete(old);
        return ToResponse(venue);
    }

    // Closing a venue stops new bookings; existing bookings remain readable.
    public async Task<VenueResponse> SetOpenAsync(Guid id, bool open, uint expectedVersion)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        // Before any plain read: two closings at once can't leave no venue open.
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM venues WHERE is_active = 1 FOR UPDATE");
        var venue = await LoadAsync(id);
        RowVersion.Ensure(venue.Version, expectedVersion);
        if (venue.IsActive == open) return ToResponse(venue);

        if (!open)
        {
            if (!await _db.Venues.AnyAsync(v => v.Id != id && v.IsActive)) throw Errors.LastOpenVenue();
            var now = DateTime.UtcNow;
            var bookings = await _db.Bookings.CountAsync(b => b.VenueId == id && b.EndAt > now && b.Status == BookingStatus.Confirmed);
            if (bookings > 0) throw Errors.VenueHasOpenBookings(bookings);
        }

        venue.IsActive = open;
        _audit.Record(venue, venue.Id, AuditAction.Updated, open ? "Venue reopened" : "Venue closed");
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return ToResponse(venue);
    }

    public async Task<VenueResponse> RemoveLogoAsync(Guid id, uint expectedVersion, bool admin = false)
    {
        var venue = await LoadAsync(id);
        RowVersion.Ensure(venue.Version, expectedVersion);
        var old = LogoOf(venue, admin);
        SetLogoOf(venue, admin, null);
        _audit.Record(venue, venue.Id, AuditAction.Updated);
        await _db.SaveChangesAsync();
        _uploads.Delete(old);
        return ToResponse(venue);
    }

    private static string? LogoOf(Venue venue, bool admin) => admin ? venue.AdminLogoFile : venue.LogoFile;

    private static void SetLogoOf(Venue venue, bool admin, string? file)
    {
        if (admin) venue.AdminLogoFile = file;
        else venue.LogoFile = file;
    }

    public async Task<IReadOnlyList<HolidayResponse>> ListHolidaysAsync(Guid venueId, int? year)
    {
        await LoadAsync(venueId);
        var holidays = _db.Holidays.AsNoTracking().Where(h => h.VenueId == venueId);
        if (year is { } y) holidays = holidays.Where(h => h.HolidayDate >= new DateOnly(y, 1, 1) && h.HolidayDate <= new DateOnly(y, 12, 31));
        return await holidays.OrderBy(h => h.HolidayDate).Select(h => new HolidayResponse(h.Id, h.HolidayDate, h.Name)).ToListAsync();
    }

    public async Task<HolidayResponse> AddHolidayAsync(Guid venueId, HolidayRequest request)
    {
        await LoadAsync(venueId);
        var date = request.Date!.Value;
        if (await _db.Holidays.AnyAsync(h => h.VenueId == venueId && h.HolidayDate == date)) throw Errors.HolidayExists(date);

        var holiday = new Holiday { VenueId = venueId, HolidayDate = date, Name = request.Name.Trim() };
        _db.Holidays.Add(holiday);
        // Prices of that day change for bookings made from now on.
        _audit.Record(holiday, holiday.Id, AuditAction.Created);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation("ux_holidays_venue_id_date"))
        {
            throw Errors.HolidayExists(date);
        }
        return new HolidayResponse(holiday.Id, holiday.HolidayDate, holiday.Name);
    }

    public async Task DeleteHolidayAsync(Guid id)
    {
        var holiday = await _db.Holidays.FirstOrDefaultAsync(h => h.Id == id) ?? throw CommonErrors.NotFound("Holiday");
        await _access.EnsureStaffAtAsync(holiday.VenueId);
        _audit.Record(holiday, holiday.Id, AuditAction.Deleted);
        _db.Holidays.Remove(holiday);
        await _db.SaveChangesAsync();
    }

    public async Task<CancellationPoliciesResponse> GetCancellationPoliciesAsync(Guid venueId)
    {
        var venue = await _db.Venues.AsNoTracking().FirstOrDefaultAsync(v => v.Id == venueId) ?? throw CommonErrors.NotFound("Venue");
        return new CancellationPoliciesResponse(venueId, await PolicyLinesAsync(venueId), venue.Version);
    }

    // The policies are one set; they move the venue's version, so two admins editing it at once
    // are told (VERSION_MISMATCH) instead of the second quietly replacing the first.
    public async Task<CancellationPoliciesResponse> SetCancellationPoliciesAsync(Guid venueId, CancellationPoliciesRequest request, uint expectedVenueVersion)
    {
        var venue = await LoadAsync(venueId);
        RowVersion.Ensure(venue.Version, expectedVenueVersion);
        if (request.Lines.Count == 0 || request.Lines.Select(l => l.MinHoursBefore).Distinct().Count() != request.Lines.Count)
        {
            throw CommonErrors.Create(CommonErrors.ValidationFailed, ("field", "lines"));
        }

        var current = await _db.CancellationPolicies.Where(p => p.VenueId == venueId).ToListAsync();
        _db.CancellationPolicies.RemoveRange(current);
        _db.CancellationPolicies.AddRange(request.Lines.Select(l => ToRow(venueId, l)));
        venue.UpdatedAt = DateTime.UtcNow;
        _audit.Record(venue, venue.Id, AuditAction.Updated,
            "Cancellation policy: " + string.Join(", ", request.Lines.OrderByDescending(l => l.MinHoursBefore).Select(l => $"{l.MinHoursBefore}h {l.RefundPercent}%")));
        await _db.SaveChangesAsync();

        return new CancellationPoliciesResponse(venueId, await PolicyLinesAsync(venueId), venue.Version);
    }

    private async Task<IReadOnlyList<CancellationPolicyLine>> PolicyLinesAsync(Guid venueId) =>
        await _db.CancellationPolicies.AsNoTracking()
            .Where(p => p.VenueId == venueId)
            .OrderByDescending(p => p.MinHoursBefore)
            .Select(p => new CancellationPolicyLine(p.MinHoursBefore, p.RefundPercent, p.AllowReschedule))
            .ToListAsync();

    private static CancellationPolicy ToRow(Guid venueId, CancellationPolicyLine line) => new()
    {
        VenueId = venueId,
        MinHoursBefore = line.MinHoursBefore,
        RefundPercent = line.RefundPercent,
        AllowReschedule = line.AllowReschedule
    };

    private static void Apply(Venue venue, UpdateVenueRequest request)
    {
        if (request.MinBookingMinutes % 30 != 0) throw CommonErrors.Create(CommonErrors.ValidationFailed, ("field", "minBookingMinutes"));
        venue.Name = request.Name.Trim();
        venue.Address = request.Address?.Trim();
        venue.Phone = request.Phone?.Trim();
        venue.MinBookingMinutes = request.MinBookingMinutes;
        venue.MaxAdvanceDays = request.MaxAdvanceDays;
        venue.CustomerPayAtVenueLimit = request.CustomerPayAtVenueLimit;
        if (string.IsNullOrWhiteSpace(request.BrandColor)) venue.BrandColor = null;
        else if (BrandColor.IsUsable(request.BrandColor)) venue.BrandColor = BrandColor.Normalize(request.BrandColor);
        else throw Errors.BrandColorInvalid(BrandColor.MinContrastWithWhite);
    }

    private async Task SaveAsync(string code)
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation("ux_venues_code"))
        {
            throw Errors.CodeAlreadyExists(code);
        }
    }

    // Only a venue the caller works at (A65).
    private async Task<Venue> LoadAsync(Guid id)
    {
        var venue = await _db.Venues.FirstOrDefaultAsync(v => v.Id == id) ?? throw CommonErrors.NotFound("Venue");
        await _access.EnsureStaffAtAsync(venue.Id);
        return venue;
    }

    public static VenueResponse ToResponse(Venue v) => new(
        v.Id, v.Code, v.Name, v.Address, v.Phone, v.TimeZone, v.MinBookingMinutes, v.MaxAdvanceDays,
        v.CustomerPayAtVenueLimit, UploadStore.Url(v.LogoFile), v.BrandColor, UploadStore.Url(v.AdminLogoFile),
        v.IsActive, v.Version);
}
