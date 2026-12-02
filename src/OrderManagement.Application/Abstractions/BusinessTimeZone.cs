namespace OrderManagement.Application.Abstractions;

/// <summary>Brasília time (America/Sao_Paulo): the reference for "a day" in filters and for dates shown to clients.</summary>
public sealed class BusinessTimeZone
{
    public const string TimeZoneId = "America/Sao_Paulo";

    private readonly TimeZoneInfo _timeZone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    public DateTimeOffset StartOfDayUtc(DateOnly date)
    {
        var localMidnight = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(localMidnight, _timeZone.GetUtcOffset(localMidnight)).ToUniversalTime();
    }

    public DateTimeOffset EndOfDayExclusiveUtc(DateOnly date) => StartOfDayUtc(date.AddDays(1));

    public DateTimeOffset ToBusinessTime(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, _timeZone);
}
