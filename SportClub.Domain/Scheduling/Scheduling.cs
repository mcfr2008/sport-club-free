using SportClub.Domain.Entities;

namespace SportClub.Domain.Scheduling;

// Field time is counted in 30-minute units (docs/SPEC.md §12 A3). A unit starts on :00 or :30
// UTC, which is :00 or :30 in every time zone a whole number of hours (or half hours) from UTC.
public static class TimeUnits
{
    public const int Minutes = 30;
    public static readonly TimeSpan Length = TimeSpan.FromMinutes(Minutes);

    public static bool IsAligned(DateTime time) => time.Ticks % Length.Ticks == 0;

    // The start of every unit in [start, end).
    public static IEnumerable<DateTime> Between(DateTime start, DateTime end)
    {
        for (var unit = start; unit < end; unit += Length) yield return unit;
    }
}

// Fields inside fields: an 11-a-side split into two 7-a-sides (docs/ERD.md §2).
public static class FieldTree
{
    // The field and every field inside it, at any depth: the fields whose units a booking of
    // `fieldId` takes. Booking a parent takes its children; booking a child takes only itself,
    // and still collides with a parent booking, which took the child's units too.
    public static IReadOnlySet<Guid> SelfAndDescendants(Guid fieldId, IEnumerable<(Guid Id, Guid? ParentId)> fields)
    {
        var children = fields.Where(f => f.ParentId != null).ToLookup(f => f.ParentId!.Value, f => f.Id);
        var result = new HashSet<Guid> { fieldId };
        var queue = new Queue<Guid>([fieldId]);
        while (queue.TryDequeue(out var current))
        {
            foreach (var child in children[current])
            {
                if (result.Add(child)) queue.Enqueue(child);
            }
        }
        return result;
    }

    // Setting `parentId` as the parent of `fieldId` would make a loop (a field inside itself).
    public static bool WouldLoop(Guid fieldId, Guid parentId, IEnumerable<(Guid Id, Guid? ParentId)> fields) =>
        SelfAndDescendants(fieldId, fields).Contains(parentId);
}

// Opening hours of one day as minutes from local midnight: [Open, Close). A close of 00:00
// means midnight at the end of the day (1440), so "16:00-00:00" is open until midnight.
public readonly record struct DayWindow(int Open, int Close)
{
    public const int EndOfDay = 24 * 60;

    public static int Minute(TimeOnly time) => time.Hour * 60 + time.Minute;

    public static int CloseMinute(TimeOnly time) => time == TimeOnly.MinValue ? EndOfDay : Minute(time);

    // null: closed that day, or no hours set for it.
    public static DayWindow? Of(FieldOpeningHour? hours) =>
        hours == null || hours.IsClosed ? null : new DayWindow(Minute(hours.OpenTime), CloseMinute(hours.CloseTime));

    public bool IsValid => Open >= 0 && Close <= EndOfDay && Close > Open;

    public bool Covers(int fromMinute, int toMinute) => fromMinute >= Open && toMinute <= Close;
}
