using SportClub.Domain.Identity;

namespace SportClub.Tests;

public class UsernamesTests
{
    [Theory]
    [InlineData(" Somchai ", "somchai")]
    [InlineData("TEAM.Lion_9", "team.lion_9")]
    public void Normalize_trims_and_lowers(string input, string expected) =>
        Assert.Equal(expected, Usernames.Normalize(input));

    [Theory]
    [InlineData("abc", true)]
    [InlineData("ab", false)]
    [InlineData("som chai", false)]
    [InlineData("สมชาย", false)]
    [InlineData("a-b-c", false)]
    public void IsValid(string normalized, bool expected) =>
        Assert.Equal(expected, Usernames.IsValid(normalized));
}

public class PhoneNumbersTests
{
    [Theory]
    [InlineData("0812345678", "+66812345678")]
    [InlineData("081-234-5678", "+66812345678")]
    [InlineData("+66 81 234 5678", "+66812345678")]
    [InlineData("66812345678", "+66812345678")]
    [InlineData("02-123-4567", "+6621234567")]
    public void Normalize_reads_thai_numbers(string input, string expected) =>
        Assert.Equal(expected, PhoneNumbers.Normalize(input));

    [Theory]
    [InlineData("12345")]
    [InlineData("hello")]
    [InlineData("0")]
    public void Normalize_refuses_what_is_not_a_number(string input) =>
        Assert.Null(PhoneNumbers.Normalize(input));

    [Theory]
    [InlineData("0812345678", true)]
    [InlineData("+66812345678", true)]
    [InlineData("somchai", false)]
    [InlineData("user123", false)]
    public void LooksLikePhone(string login, bool expected) =>
        Assert.Equal(expected, PhoneNumbers.LooksLikePhone(login));
}

public class LoginLockoutTests
{
    private static readonly DateTime Now = new(2026, 10, 21, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid User = Guid.CreateVersion7();

    private static void Fail(LoginLockout lockout, string address, int times, DateTime? at = null)
    {
        for (var i = 0; i < times; i++) lockout.Failed(User, address, at ?? Now);
    }

    [Fact]
    public void Locks_the_address_on_the_fifth_failure()
    {
        var lockout = new LoginLockout();
        Fail(lockout, "1.1.1.1", 4);
        Assert.Null(lockout.LockedUntil(User, "1.1.1.1", Now));
        Fail(lockout, "1.1.1.1", 1);
        Assert.Equal(Now.AddMinutes(15), lockout.LockedUntil(User, "1.1.1.1", Now));
    }

    [Fact]
    public void Another_address_can_still_sign_in()
    {
        var lockout = new LoginLockout();
        Fail(lockout, "1.1.1.1", 5);
        Assert.Null(lockout.LockedUntil(User, "2.2.2.2", Now));
        Assert.Null(lockout.LockedUntil(Guid.CreateVersion7(), "1.1.1.1", Now));
    }

    [Fact]
    public void The_lock_ends_and_counting_starts_again()
    {
        var lockout = new LoginLockout();
        Fail(lockout, "1.1.1.1", 5);
        var later = Now.AddMinutes(15);
        Assert.Null(lockout.LockedUntil(User, "1.1.1.1", later));
        Fail(lockout, "1.1.1.1", 4, later);
        Assert.Null(lockout.LockedUntil(User, "1.1.1.1", later));
    }

    [Fact]
    public void Slow_guesses_from_one_address_still_add_up()
    {
        var lockout = new LoginLockout();
        for (var i = 0; i < 5; i++) Fail(lockout, "1.1.1.1", 1, Now.AddMinutes(10 * i));
        Assert.NotNull(lockout.LockedUntil(User, "1.1.1.1", Now.AddMinutes(40)));
    }

    [Fact]
    public void The_right_password_starts_that_address_again()
    {
        var lockout = new LoginLockout();
        Fail(lockout, "1.1.1.1", 4);
        lockout.Succeeded(User, "1.1.1.1");
        Fail(lockout, "1.1.1.1", 4);
        Assert.Null(lockout.LockedUntil(User, "1.1.1.1", Now));
    }

    [Fact]
    public void Fifty_failures_from_ten_addresses_lock_the_whole_account()
    {
        var lockout = new LoginLockout();
        for (var i = 0; i < 9; i++) Fail(lockout, $"1.1.1.{i}", 5);
        Fail(lockout, "1.1.1.9", 4);
        Assert.Null(lockout.LockedUntil(User, "2.2.2.2", Now));
        Fail(lockout, "1.1.1.9", 1);
        Assert.Equal(Now.AddMinutes(15), lockout.LockedUntil(User, "2.2.2.2", Now));
    }

    [Fact]
    public void Guesses_past_the_address_limit_do_not_count_to_the_account()
    {
        var lockout = new LoginLockout();
        Fail(lockout, "1.1.1.1", 100);
        Assert.Null(lockout.LockedUntil(User, "2.2.2.2", Now));
    }

    [Fact]
    public void One_address_coming_back_after_each_lock_never_locks_the_account()
    {
        var lockout = new LoginLockout();
        for (var round = 0; round < 20; round++) Fail(lockout, "1.1.1.1", 5, Now.AddMinutes(15 * round));
        Assert.Null(lockout.LockedUntil(User, "2.2.2.2", Now.AddMinutes(15 * 19)));
    }

    [Fact]
    public void A_sign_in_elsewhere_does_not_forget_the_other_addresses()
    {
        var lockout = new LoginLockout();
        Fail(lockout, "1.1.1.1", 5);
        lockout.Succeeded(User, "2.2.2.2");
        Assert.NotNull(lockout.LockedUntil(User, "1.1.1.1", Now));
    }

    [Fact]
    public void Clear_ends_every_lock_of_the_account()
    {
        var lockout = new LoginLockout();
        Fail(lockout, "1.1.1.1", 5);
        lockout.Clear(User);
        Assert.Null(lockout.LockedUntil(User, "1.1.1.1", Now));
    }
}

public class RefreshTokensTests
{
    private static readonly DateTime Now = new(2026, 10, 21, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(0, true)]
    [InlineData(9, true)]
    [InlineData(10, false)]
    [InlineData(60, false)]
    public void An_exchanged_token_is_the_other_tab_for_moments(int secondsAgo, bool expected) =>
        Assert.Equal(expected, RefreshTokens.WasJustExchanged(new() { RevokedAt = Now.AddSeconds(-secondsAgo), ReplacedById = Guid.CreateVersion7() }, Now));

    [Fact]
    public void A_token_signed_out_is_never_the_other_tab() =>
        Assert.False(RefreshTokens.WasJustExchanged(new() { RevokedAt = Now, ReplacedById = null }, Now));
}
