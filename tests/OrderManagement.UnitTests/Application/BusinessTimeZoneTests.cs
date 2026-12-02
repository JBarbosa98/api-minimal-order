using OrderManagement.Application.Abstractions;

namespace OrderManagement.UnitTests.Application;

public sealed class BusinessTimeZoneTests
{
    private readonly BusinessTimeZone _timeZone = new();

    [Fact]
    public void StartOfDayUtc_ConvertsBrasiliaMidnightToUtc()
    {
        var start = _timeZone.StartOfDayUtc(new DateOnly(2026, 1, 31));

        Assert.Equal(new DateTimeOffset(2026, 1, 31, 3, 0, 0, TimeSpan.Zero), start);
    }

    [Fact]
    public void EndOfDayExclusiveUtc_IsNextBrasiliaMidnight()
    {
        var end = _timeZone.EndOfDayExclusiveUtc(new DateOnly(2026, 1, 31));

        Assert.Equal(new DateTimeOffset(2026, 2, 1, 3, 0, 0, TimeSpan.Zero), end);
    }

    [Fact]
    public void ToBusinessTime_UsesBrasiliaOffset()
    {
        var local = _timeZone.ToBusinessTime(new DateTimeOffset(2026, 2, 1, 1, 0, 0, TimeSpan.Zero));

        Assert.Equal(TimeSpan.FromHours(-3), local.Offset);
        Assert.Equal(new DateTime(2026, 1, 31, 22, 0, 0), local.DateTime);
    }
}
