using SportClub.Domain.Venues;

namespace SportClub.Tests;

public class BrandColorTests
{
    [Theory]
    [InlineData("#16803c", "#16803C")]
    [InlineData(" #0A1B2C ", "#0A1B2C")]
    [InlineData("16803c", null)]
    [InlineData("#16803", null)]
    [InlineData("#16803cc", null)]
    [InlineData("#GG803C", null)]
    [InlineData("red", null)]
    [InlineData(null, null)]
    public void Colours_are_hex_and_kept_upper_case(string? value, string? expected) => Assert.Equal(expected, BrandColor.Normalize(value));

    [Fact]
    public void Contrast_is_the_wcag_ratio_with_white()
    {
        Assert.Equal(21, BrandColor.ContrastWithWhite("#000000"), 2);
        Assert.Equal(1, BrandColor.ContrastWithWhite("#FFFFFF"), 2);
        Assert.Equal(5.0, BrandColor.ContrastWithWhite("#16803C"), 1);
    }

    [Theory]
    [InlineData("#16803C", true)] // the web's own green
    [InlineData("#1D4ED8", true)] // a deep blue
    [InlineData("#000000", true)]
    [InlineData("#FACC15", false)] // yellow: white on it can't be read
    [InlineData("#22C55E", false)] // a light green
    [InlineData("#FFFFFF", false)]
    [InlineData("nope", false)]
    public void White_text_must_read_on_the_colour(string value, bool usable) => Assert.Equal(usable, BrandColor.IsUsable(value));
}
