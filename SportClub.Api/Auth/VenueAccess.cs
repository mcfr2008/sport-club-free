using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Auth;

// Which branches the caller works at (docs/SPEC.md A65): an OWNER every one; staff, admins and
// coaches those in user_venues; anyone else none. Read once per request. A staff check on
// something of a venue asks IsStaffAtAsync(that venue), not CurrentUser.IsStaff, so staff of one
// branch don't see or change another's.
public class VenueAccess
{
    private readonly SportClubDbContext _db;
    private readonly CurrentUser _caller;
    private HashSet<Guid>? _venues;

    public VenueAccess(SportClubDbContext db, CurrentUser caller)
    {
        _db = db;
        _caller = caller;
    }

    public bool IsOwner => _caller.IsOwner;

    // null = every venue (an OWNER).
    public async Task<IReadOnlySet<Guid>?> VenueIdsAsync()
    {
        if (_caller.IsOwner) return null;
        if (_caller.IdOrNull is not { } id) return new HashSet<Guid>();
        return _venues ??= (await _db.UserVenues.AsNoTracking().Where(v => v.UserId == id).Select(v => v.VenueId).ToListAsync()).ToHashSet();
    }

    // As a list for queries (EF can't translate a set's Contains everywhere; CLAUDE.md, Query); null = every venue.
    public async Task<List<Guid>?> VenueListAsync() => await VenueIdsAsync() is { } set ? set.ToList() : null;

    public async Task<bool> WorksAtAsync(Guid venueId) => await VenueIdsAsync() is not { } set || set.Contains(venueId);

    // Staff or an admin of this venue (an OWNER always).
    public async Task<bool> IsStaffAtAsync(Guid venueId) => (_caller.IsStaff || _caller.IsOwner) && await WorksAtAsync(venueId);

    public async Task EnsureStaffAtAsync(Guid venueId)
    {
        if (!await IsStaffAtAsync(venueId)) throw Errors.VenueNotAssigned();
    }

    // The same, for something that has a field (a price rule, a block).
    public async Task EnsureStaffAtFieldAsync(Guid fieldId) =>
        await EnsureStaffAtAsync(await _db.Fields.AsNoTracking().Where(f => f.Id == fieldId).Select(f => f.VenueId).FirstOrDefaultAsync());

    // Any staff work at all, whatever the branch (customers and teams belong to no venue).
    public bool IsStaffAnywhere => _caller.IsStaff || _caller.IsOwner;
}
