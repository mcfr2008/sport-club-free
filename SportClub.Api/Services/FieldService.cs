using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using SportClub.Domain.Entities;
using SportClub.Domain.Scheduling;
using SportClub.Domain.Venues;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

public class FieldService : IFieldService
{
    private readonly SportClubDbContext _db;
    private readonly AuditWriter _audit;
    private readonly VenueAccess _access;

    public FieldService(SportClubDbContext db, AuditWriter audit, VenueAccess access)
    {
        _access = access;
        _db = db;
        _audit = audit;
    }

    // ------------------------------------------------------------------ fields

    public async Task<IReadOnlyList<FieldResponse>> ListAsync(FieldQuery query)
    {
        var fields = _db.Fields.AsNoTracking().Include(f => f.OpeningHours).AsQueryable();
        if (query.VenueId is { } venueId) fields = fields.Where(f => f.VenueId == venueId);
        if (query.FieldType is { } type) fields = fields.Where(f => f.FieldType == type);
        if (!query.IncludeInactive) fields = fields.Where(f => f.IsActive);

        var list = await fields.OrderBy(f => f.SortOrder).ThenBy(f => f.Code).ToListAsync();
        var children = await ChildrenAsync(list.Select(f => f.Id).ToList());
        return list.Select(f => ToResponse(f, children[f.Id].ToList())).ToList();
    }

    public async Task<FieldResponse> GetAsync(Guid id)
    {
        // Open to anyone.
        var field = await _db.Fields.AsNoTracking().Include(f => f.OpeningHours).FirstOrDefaultAsync(f => f.Id == id) ?? throw CommonErrors.NotFound("Field");
        return ToResponse(field, (await ChildrenAsync([id]))[id].ToList());
    }

    public async Task<FieldResponse> CreateAsync(FieldRequest request)
    {
        var venueId = request.VenueId ?? throw CommonErrors.Create(CommonErrors.ValidationFailed, ("field", "venueId"));
        if (!await _db.Venues.AnyAsync(v => v.Id == venueId && v.IsActive)) throw CommonErrors.NotFound("Venue");
        await _access.EnsureStaffAtAsync(venueId);
        var field = new Field { VenueId = venueId };
        await ApplyAsync(field, request);
        _db.Fields.Add(field);
        _audit.Record(field, field.Id, AuditAction.Created);
        await SaveAsync(field.Code);
        return ToResponse(field, []);
    }

    public async Task<FieldResponse> UpdateAsync(Guid id, FieldRequest request, uint expectedVersion)
    {
        var field = await LoadAsync(id);
        RowVersion.Ensure(field.Version, expectedVersion);
        // Moving a field in or out of another changes which bookings collide: not while it has bookings ahead.
        if (request.ParentFieldId != field.ParentFieldId) await EnsureNoFutureBookingsAsync(id);
        await ApplyAsync(field, request);
        _audit.Record(field, field.Id, AuditAction.Updated);
        await SaveAsync(field.Code);
        return ToResponse(field, (await ChildrenAsync([id]))[id].ToList());
    }

    public async Task DeactivateAsync(Guid id)
    {
        var field = await LoadAsync(id);
        if (!field.IsActive) return;
        await EnsureNoFutureBookingsAsync(id);

        field.IsActive = false;
        _audit.Record(field, field.Id, AuditAction.Updated);
        await _db.SaveChangesAsync();
    }

    public async Task<FieldResponse> SetOpeningHoursAsync(Guid id, OpeningHoursRequest request, uint expectedVersion)
    {
        var field = await LoadAsync(id);
        RowVersion.Ensure(field.Version, expectedVersion);

        var days = request.Days;
        if (days.Count != 7 || days.Select(d => d.DayOfWeek).Distinct().Count() != 7 || days.Any(d => d.DayOfWeek is < 0 or > 6))
        {
            throw Errors.OpeningHoursInvalid();
        }
        foreach (var day in days.Where(d => !d.IsClosed))
        {
            var window = new DayWindow(DayWindow.Minute(day.OpenTime), DayWindow.CloseMinute(day.CloseTime));
            if (!window.IsValid || !OnUnit(day.OpenTime) || !OnUnit(day.CloseTime)) throw Errors.OpeningHoursInvalid();
        }

        _db.FieldOpeningHours.RemoveRange(field.OpeningHours);
        field.OpeningHours = days.OrderBy(d => d.DayOfWeek).Select(d => new FieldOpeningHour
        {
            FieldId = id,
            DayOfWeek = d.DayOfWeek,
            OpenTime = d.OpenTime,
            CloseTime = d.CloseTime,
            IsClosed = d.IsClosed
        }).ToList();
        field.UpdatedAt = DateTime.UtcNow; // moves the field's version: the hours are part of it
        await _db.SaveChangesAsync();
        return await GetAsync(id);
    }

    // ------------------------------------------------------------- price rules

    public async Task<IReadOnlyList<PriceRuleResponse>> ListPriceRulesAsync(Guid fieldId, bool includeInactive)
    {
        await LoadAsync(fieldId);
        var rules = _db.PriceRules.AsNoTracking().Where(r => r.FieldId == fieldId);
        if (!includeInactive) rules = rules.Where(r => r.IsActive);
        return (await rules.OrderBy(r => r.DayType).ThenBy(r => r.StartTime).ThenByDescending(r => r.Priority).ToListAsync())
            .Select(ToResponse).ToList();
    }

    public async Task<PriceRuleResponse> AddPriceRuleAsync(Guid fieldId, PriceRuleRequest request)
    {
        await LoadAsync(fieldId);
        var rule = new PriceRule { FieldId = fieldId };
        Apply(rule, request);
        _db.PriceRules.Add(rule);
        _audit.Record(rule, rule.Id, AuditAction.Created);
        await _db.SaveChangesAsync();
        return ToResponse(rule);
    }

    // Bookings already made keep their price (booking_price_lines); only new ones see the change.
    public async Task<PriceRuleResponse> UpdatePriceRuleAsync(Guid id, UpdatePriceRuleRequest request, uint expectedVersion)
    {
        var rule = await _db.PriceRules.FirstOrDefaultAsync(r => r.Id == id) ?? throw CommonErrors.NotFound("Price rule");
        await _access.EnsureStaffAtAsync(await _db.Fields.Where(f => f.Id == rule.FieldId).Select(f => f.VenueId).FirstAsync());
        RowVersion.Ensure(rule.Version, expectedVersion);
        Apply(rule, request);
        _audit.Record(rule, rule.Id, AuditAction.Updated, request.Reason.Trim());
        await _db.SaveChangesAsync();
        return ToResponse(rule);
    }

    public async Task DeactivatePriceRuleAsync(Guid id, string? reason)
    {
        var rule = await _db.PriceRules.FirstOrDefaultAsync(r => r.Id == id) ?? throw CommonErrors.NotFound("Price rule");
        await _access.EnsureStaffAtAsync(await _db.Fields.Where(f => f.Id == rule.FieldId).Select(f => f.VenueId).FirstAsync());
        if (!rule.IsActive) return;
        rule.IsActive = false;
        _audit.Record(rule, rule.Id, AuditAction.Updated, reason);
        await _db.SaveChangesAsync();
    }

    // ------------------------------------------------------------------ helpers

    private static void Apply(PriceRule rule, PriceRuleRequest request)
    {
        var start = DayWindow.Minute(request.StartTime);
        var end = DayWindow.CloseMinute(request.EndTime);
        if (end <= start || !OnUnit(request.StartTime) || !OnUnit(request.EndTime)
            || request.EffectiveTo < request.EffectiveFrom)
        {
            throw Errors.PriceRuleInvalid();
        }

        rule.Name = request.Name.Trim();
        rule.DayType = request.DayType!.Value;
        rule.StartTime = request.StartTime;
        rule.EndTime = request.EndTime;
        rule.PricePerHour = request.PricePerHour;
        rule.Priority = request.Priority;
        rule.EffectiveFrom = request.EffectiveFrom!.Value;
        rule.EffectiveTo = request.EffectiveTo;
    }

    private async Task ApplyAsync(Field field, FieldRequest request)
    {
        var type = request.FieldType!.Value;
        if (!Sports.Fits(type, request.Surface!.Value)) throw Errors.SurfaceNotForSport(type, request.Surface.Value);

        // A field inside another is for the same sport (A62): its parent, and the fields inside it.
        var sport = Sports.Of(type);
        var venueFields = await _db.Fields.Where(f => f.VenueId == field.VenueId)
            .Select(f => new { f.Id, f.ParentFieldId, f.IsActive, f.FieldType }).ToListAsync();
        if (request.ParentFieldId is { } parentId)
        {
            var parent = venueFields.FirstOrDefault(f => f.Id == parentId);
            if (parent == null || !parent.IsActive || parentId == field.Id
                || FieldTree.WouldLoop(field.Id, parentId, venueFields.Select(f => (f.Id, f.ParentFieldId))))
            {
                throw Errors.InvalidParentField();
            }
            if (Sports.Of(parent.FieldType) != sport) throw Errors.FieldSportMismatch();
        }
        if (venueFields.Any(f => f.ParentFieldId == field.Id && f.IsActive && Sports.Of(f.FieldType) != sport)) throw Errors.FieldSportMismatch();

        field.ParentFieldId = request.ParentFieldId;
        field.Code = request.Code.ToUpperInvariant();
        field.Name = request.Name.Trim();
        field.FieldType = type;
        field.Surface = request.Surface.Value;
        field.IsIndoor = request.IsIndoor;
        field.SortOrder = request.SortOrder;

        if (await _db.Fields.AnyAsync(f => f.VenueId == field.VenueId && f.Code == field.Code && f.Id != field.Id))
        {
            throw Errors.CodeAlreadyExists(field.Code);
        }
    }

    // A booking ahead that holds units of this field: its own, or a parent's that took this one's.
    private async Task EnsureNoFutureBookingsAsync(Guid fieldId)
    {
        var now = DateTime.UtcNow;
        var count = await _db.SlotUnits
            .Where(u => u.FieldId == fieldId && u.UnitStart >= now)
            .Select(u => u.SlotId)
            .Distinct()
            .CountAsync();
        if (count > 0) throw Errors.FieldHasFutureBookings(count);
    }

    private async Task<ILookup<Guid, Guid>> ChildrenAsync(IReadOnlyCollection<Guid> parentIds) =>
        (await _db.Fields.AsNoTracking()
            .Where(f => f.ParentFieldId != null && parentIds.Contains(f.ParentFieldId.Value) && f.IsActive)
            .Select(f => new { ParentId = f.ParentFieldId!.Value, f.Id })
            .ToListAsync())
        .ToLookup(f => f.ParentId, f => f.Id);

    private async Task SaveAsync(string code)
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation("ux_fields_venue_id_code"))
        {
            throw Errors.CodeAlreadyExists(code);
        }
    }

    // Only a field of a venue the caller works at (A65).
    private async Task<Field> LoadAsync(Guid id)
    {
        var field = await _db.Fields.Include(f => f.OpeningHours).FirstOrDefaultAsync(f => f.Id == id) ?? throw CommonErrors.NotFound("Field");
        await _access.EnsureStaffAtAsync(field.VenueId);
        return field;
    }

    private static bool OnUnit(TimeOnly time) => time.Second == 0 && time.Minute % TimeUnits.Minutes == 0;

    private static FieldResponse ToResponse(Field f, IReadOnlyList<Guid> childIds) => new(
        f.Id, f.VenueId, f.ParentFieldId, childIds, f.Code, f.Name, f.FieldType, Sports.Of(f.FieldType), f.Surface, f.IsIndoor, f.SortOrder, f.IsActive,
        f.OpeningHours.OrderBy(h => h.DayOfWeek).Select(h => new OpeningDay(h.DayOfWeek, h.OpenTime, h.CloseTime, h.IsClosed)).ToList(),
        f.Version);

    private static PriceRuleResponse ToResponse(PriceRule r) => new(
        r.Id, r.FieldId, r.Name, r.DayType, r.StartTime, r.EndTime, r.PricePerHour, r.Priority, r.EffectiveFrom, r.EffectiveTo,
        r.IsActive, r.Version);
}
