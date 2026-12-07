using SportClub.Domain.Entities;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

public static class SlotRelease
{
    public static async Task ReleaseAsync(SportClubDbContext db, Guid slotId, DateTime now)
    {
        await db.SlotUnits.Where(u => u.SlotId == slotId).ExecuteDeleteAsync();
        await db.Slots
            .Where(s => s.Id == slotId && s.Status != SlotStatus.Released)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, SlotStatus.Released)
                .SetProperty(x => x.ReleasedAt, now)
                .SetProperty(x => x.Version, x => x.Version + 1)
                .SetProperty(x => x.UpdatedAt, now));
    }
}
