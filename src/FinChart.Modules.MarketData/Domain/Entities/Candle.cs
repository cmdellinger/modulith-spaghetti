using FinChart.Core.Common.Interfaces;

namespace FinChart.Modules.MarketData.Domain.Entities;

/// <summary>
/// Represents a candlestick (OHLCV) data point
/// </summary>
public class Candle : IEntity<long>
{
    public long Id { get; private set; }

    /// <summary>
    /// Opening time of the candle
    /// </summary>
    public DateTime Time { get; private set; }

    /// <summary>
    /// Trading symbol (e.g., BTCUSDT)
    /// </summary>
    public string Symbol { get; private set; } = string.Empty;

    /// <summary>
    /// Exchange name (e.g., binance, bybit)
    /// </summary>
    public string Exchange { get; private set; } = string.Empty;

    /// <summary>
    /// Timeframe (e.g., 1m, 5m, 1h)
    /// </summary>
    public string Timeframe { get; private set; } = string.Empty;

    /// <summary>
    /// Opening price
    /// </summary>
    public decimal Open { get; private set; }

    /// <summary>
    /// Highest price during the period
    /// </summary>
    public decimal High { get; private set; }

    /// <summary>
    /// Lowest price during the period
    /// </summary>
    public decimal Low { get; private set; }

    /// <summary>
    /// Closing price
    /// </summary>
    public decimal Close { get; private set; }

    /// <summary>
    /// Volume in base currency
    /// </summary>
    public decimal Volume { get; private set; }

    /// <summary>
    /// Volume in quote currency (optional)
    /// </summary>
    public decimal? QuoteVolume { get; private set; }

    /// <summary>
    /// Number of trades during the period (optional)
    /// </summary>
    public int? NumberOfTrades { get; private set; }

    /// <summary>
    /// When this record was created
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    // EF Core constructor
    private Candle() { }

    /// <summary>
    /// Creates a new candle
    /// </summary>
    public static Candle Create(
        DateTime time,
        string symbol,
        string exchange,
        string timeframe,
        decimal open,
        decimal high,
        decimal low,
        decimal close,
        decimal volume,
        decimal? quoteVolume = null,
        int? numberOfTrades = null)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            throw new ArgumentException("Symbol cannot be empty", nameof(symbol));

        if (string.IsNullOrWhiteSpace(exchange))
            throw new ArgumentException("Exchange cannot be empty", nameof(exchange));

        if (string.IsNullOrWhiteSpace(timeframe))
            throw new ArgumentException("Timeframe cannot be empty", nameof(timeframe));

        if (high < low)
            throw new ArgumentException("High price cannot be less than low price");

        if (open < 0 || high < 0 || low < 0 || close < 0 || volume < 0)
            throw new ArgumentException("Prices and volume cannot be negative");

        return new Candle
        {
            Time = time,
            Symbol = symbol.ToUpperInvariant(),
            Exchange = exchange.ToLowerInvariant(),
            Timeframe = timeframe.ToLowerInvariant(),
            Open = open,
            High = high,
            Low = low,
            Close = close,
            Volume = volume,
            QuoteVolume = quoteVolume,
            NumberOfTrades = numberOfTrades,
            CreatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Updates the candle (for real-time updates to incomplete candles)
    /// </summary>
    public void Update(decimal high, decimal low, decimal close, decimal volume, decimal? quoteVolume = null, int? numberOfTrades = null)
    {
        if (high < low)
            throw new ArgumentException("High price cannot be less than low price");

        High = Math.Max(High, high);
        Low = Math.Min(Low, low);
        Close = close;
        Volume = volume;

        if (quoteVolume.HasValue)
            QuoteVolume = quoteVolume;

        if (numberOfTrades.HasValue)
            NumberOfTrades = numberOfTrades;
    }

    /// <summary>
    /// Checks if this candle is complete (time has passed)
    /// </summary>
    public bool IsComplete(TimeSpan interval)
    {
        return DateTime.UtcNow >= Time.Add(interval);
    }
}
