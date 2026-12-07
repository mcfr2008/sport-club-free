using SportClub.Domain.Entities;
using SportClub.Domain.Scheduling;

namespace SportClub.Tests;

public class TimeUnitsTests
{
    [Theory]
    [InlineData("2026-10-25T12:00:00Z", true)]
    [InlineData("2026-10-25T12:30:00Z", true)]
    [InlineData("2026-10-25T12:15:00Z", false)]
    [InlineData("2026-10-25T12:00:01Z", false)]
    public void IsAligned(string time, bool expected) =>
        Assert.Equal(expected, TimeUnits.IsAligned(DateTime.Parse(time).ToUniversalTime()));

    [Fact]
    public void Between_lists_every_unit_start()
    {
        var start = new DateTime(2026, 10, 25, 12, 0, 0, DateTimeKind.Utc);
        var units = TimeUnits.Between(start, start.AddMinutes(90)).ToList();
        Assert.Equal([start, start.AddMinutes(30), start.AddMinutes(60)], units);
    }
}

public class FieldTreeTests
{
    private static readonly Guid F11 = Guid.NewGuid(), F7A = Guid.NewGuid(), F7B = Guid.NewGuid(), F5 = Guid.NewGuid(), Inner = Guid.NewGuid();

    // F11 holds F7A and F7B; F7A holds a smaller Inner; F5 stands alone.
    private static readonly (Guid, Guid?)[] Fields = [(F11, null), (F7A, F11), (F7B, F11), (F5, null), (Inner, F7A)];

    [Fact]
    public void Booking_a_parent_takes_every_field_inside_it() =>
        Assert.Equal(new HashSet<Guid> { F11, F7A, F7B, Inner }, FieldTree.SelfAndDescendants(F11, Fields).ToHashSet());

    [Fact]
    public void Booking_a_child_takes_itself_and_what_is_inside_it_but_not_its_parent_or_sibling() =>
        Assert.Equal(new HashSet<Guid> { F7A, Inner }, FieldTree.SelfAndDescendants(F7A, Fields).ToHashSet());

    // The point of the scheme (docs/ERD.md §2): the two halves share no unit, the parent shares one with each.
    [Fact]
    public void Siblings_never_collide_and_a_parent_collides_with_each_child()
    {
        var a = FieldTree.SelfAndDescendants(F7A, Fields);
        var b = FieldTree.SelfAndDescendants(F7B, Fields);
        var parent = FieldTree.SelfAndDescendants(F11, Fields);
        Assert.Empty(a.Intersect(b));
        Assert.NotEmpty(parent.Intersect(a));
        Assert.NotEmpty(parent.Intersect(b));
        Assert.Empty(FieldTree.SelfAndDescendants(F5, Fields).Intersect(parent));
    }

    [Fact]
    public void WouldLoop_refuses_a_field_inside_its_own_child()
    {
        Assert.True(FieldTree.WouldLoop(F11, F7A, Fields));
        Assert.True(FieldTree.WouldLoop(F11, Inner, Fields));
        Assert.False(FieldTree.WouldLoop(F5, F11, Fields));
    }
}

public class DayWindowTests
{
    [Fact]
    public void A_close_of_midnight_is_the_end_of_the_day()
    {
        var window = DayWindow.Of(new FieldOpeningHour { OpenTime = new(16, 0), CloseTime = new(0, 0) })!.Value;
        Assert.Equal(new DayWindow(16 * 60, 24 * 60), window);
        Assert.True(window.Covers(23 * 60, 24 * 60));
        Assert.False(window.Covers(15 * 60 + 30, 17 * 60));
    }

    [Fact]
    public void A_closed_day_or_a_missing_one_has_no_window()
    {
        Assert.Null(DayWindow.Of(new FieldOpeningHour { OpenTime = new(8, 0), CloseTime = new(20, 0), IsClosed = true }));
        Assert.Null(DayWindow.Of(null));
    }

    [Fact]
    public void A_window_that_closes_before_it_opens_is_invalid() =>
        Assert.False(new DayWindow(20 * 60, 8 * 60).IsValid);
}
