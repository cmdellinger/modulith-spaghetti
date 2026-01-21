namespace FinChart.Core.Common.ValueObjects;

/// <summary>
/// Value object representing a chart timeframe (e.g., 1m, 5m, 1h, 1d)
/// </summary>
public sealed record TimeFrame
{
    public string Value { get; }
    public TimeSpan Interval { get; }

    private TimeFrame(string value, TimeSpan interval)
    {
        Value = value;
        Interval = interval;
    }

    public static TimeFrame Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("TimeFrame cannot be empty", nameof(value));

        var timeframe = value.ToLowerInvariant();
        var interval = ParseInterval(timeframe);

        return new TimeFrame(timeframe, interval);
    }

    private static TimeSpan ParseInterval(string timeframe)
    {
        return timeframe switch
        {
            "1m" => TimeSpan.FromMinutes(1),
            "3m" => TimeSpan.FromMinutes(3),
            "5m" => TimeSpan.FromMinutes(5),
            "15m" => TimeSpan.FromMinutes(15),
            "30m" => TimeSpan.FromMinutes(30),
            "1h" => TimeSpan.FromHours(1),
            "2h" => TimeSpan.FromHours(2),
            "4h" => TimeSpan.FromHours(4),
            "6h" => TimeSpan.FromHours(6),
            "8h" => TimeSpan.FromHours(8),
            "12h" => TimeSpan.FromHours(12),
            "1d" => TimeSpan.FromDays(1),
            "3d" => TimeSpan.FromDays(3),
            "1w" => TimeSpan.FromDays(7),
            "1M" => TimeSpan.FromDays(30), // Approximate
            _ => throw new ArgumentException($"Invalid timeframe: {timeframe}", nameof(timeframe))
        };
    }

    // Predefined timeframes
    public static TimeFrame OneMinute => Create("1m");
    public static TimeFrame ThreeMinutes => Create("3m");
    public static TimeFrame FiveMinutes => Create("5m");
    public static TimeFrame FifteenMinutes => Create("15m");
    public static TimeFrame ThirtyMinutes => Create("30m");
    public static TimeFrame OneHour => Create("1h");
    public static TimeFrame TwoHours => Create("2h");
    public static TimeFrame FourHours => Create("4h");
    public static TimeFrame SixHours => Create("6h");
    public static TimeFrame EightHours => Create("8h");
    public static TimeFrame TwelveHours => Create("12h");
    public static TimeFrame OneDay => Create("1d");
    public static TimeFrame ThreeDays => Create("3d");
    public static TimeFrame OneWeek => Create("1w");
    public static TimeFrame OneMonth => Create("1M");

    public static implicit operator string(TimeFrame timeframe) => timeframe.Value;

    public override string ToString() => Value;
}
