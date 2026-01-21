namespace FinChart.Modules.MarketData.Application.DTOs;

/// <summary>
/// Data transfer object for candle data
/// </summary>
public sealed record CandleDto
{
    public required long Id { get; init; }
    public required DateTime Time { get; init; }
    public required string Symbol { get; init; }
    public required string Exchange { get; init; }
    public required string Timeframe { get; init; }
    public required decimal Open { get; init; }
    public required decimal High { get; init; }
    public required decimal Low { get; init; }
    public required decimal Close { get; init; }
    public required decimal Volume { get; init; }
    public decimal? QuoteVolume { get; init; }
    public int? NumberOfTrades { get; init; }
    public required DateTime CreatedAt { get; init; }

    /// <summary>
    /// Creates a CandleDto from a Candle entity
    /// </summary>
    public static CandleDto FromEntity(Domain.Entities.Candle candle)
    {
        return new CandleDto
        {
            Id = candle.Id,
            Time = candle.Time,
            Symbol = candle.Symbol,
            Exchange = candle.Exchange,
            Timeframe = candle.Timeframe,
            Open = candle.Open,
            High = candle.High,
            Low = candle.Low,
            Close = candle.Close,
            Volume = candle.Volume,
            QuoteVolume = candle.QuoteVolume,
            NumberOfTrades = candle.NumberOfTrades,
            CreatedAt = candle.CreatedAt
        };
    }

    /// <summary>
    /// Creates a collection of CandleDtos from Candle entities
    /// </summary>
    public static IEnumerable<CandleDto> FromEntities(IEnumerable<Domain.Entities.Candle> candles)
    {
        return candles.Select(FromEntity);
    }

    /// <summary>
    /// Converts to OHLC array format [time, open, high, low, close] for charting libraries
    /// </summary>
    public object[] ToOHLCArray()
    {
        return new object[]
        {
            new DateTimeOffset(Time).ToUnixTimeMilliseconds(),
            Open,
            High,
            Low,
            Close
        };
    }

    /// <summary>
    /// Converts to OHLCV array format [time, open, high, low, close, volume] for charting libraries
    /// </summary>
    public object[] ToOHLCVArray()
    {
        return new object[]
        {
            new DateTimeOffset(Time).ToUnixTimeMilliseconds(),
            Open,
            High,
            Low,
            Close,
            Volume
        };
    }
}
