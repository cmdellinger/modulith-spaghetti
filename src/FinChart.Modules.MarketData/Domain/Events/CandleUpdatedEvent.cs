using FinChart.Core.Common.Interfaces;

namespace FinChart.Modules.MarketData.Domain.Events;

/// <summary>
/// Event raised when a candle is created or updated
/// </summary>
public sealed record CandleUpdatedEvent : DomainEvent
{
    public string Symbol { get; init; } = string.Empty;
    public string Exchange { get; init; } = string.Empty;
    public string Timeframe { get; init; } = string.Empty;
    public DateTime Time { get; init; }
    public decimal Open { get; init; }
    public decimal High { get; init; }
    public decimal Low { get; init; }
    public decimal Close { get; init; }
    public decimal Volume { get; init; }
    public bool IsComplete { get; init; }

    public static CandleUpdatedEvent FromCandle(
        string symbol,
        string exchange,
        string timeframe,
        DateTime time,
        decimal open,
        decimal high,
        decimal low,
        decimal close,
        decimal volume,
        bool isComplete)
    {
        return new CandleUpdatedEvent
        {
            Symbol = symbol,
            Exchange = exchange,
            Timeframe = timeframe,
            Time = time,
            Open = open,
            High = high,
            Low = low,
            Close = close,
            Volume = volume,
            IsComplete = isComplete
        };
    }
}
