using FinChart.Modules.MarketData.Domain.Entities;

namespace FinChart.Modules.Charts.Domain.Services;

/// <summary>
/// Service for aggregating candles into different timeframes
/// </summary>
public class CandleAggregationService
{
    /// <summary>
    /// Supported timeframes for aggregation
    /// </summary>
    public static readonly Dictionary<string, TimeSpan> SupportedTimeframes = new()
    {
        { "1m", TimeSpan.FromMinutes(1) },
        { "5m", TimeSpan.FromMinutes(5) },
        { "15m", TimeSpan.FromMinutes(15) },
        { "1h", TimeSpan.FromHours(1) },
        { "4h", TimeSpan.FromHours(4) },
        { "1d", TimeSpan.FromDays(1) }
    };

    /// <summary>
    /// Aggregates a collection of candles into a specified timeframe
    /// </summary>
    /// <param name="candles">Source candles to aggregate (must be sorted by time)</param>
    /// <param name="targetTimeframe">Target timeframe (e.g., "5m", "1h")</param>
    /// <returns>Aggregated candles</returns>
    public IEnumerable<Candle> AggregateCandles(IEnumerable<Candle> candles, string targetTimeframe)
    {
        if (!SupportedTimeframes.TryGetValue(targetTimeframe.ToLowerInvariant(), out var interval))
        {
            throw new ArgumentException($"Unsupported timeframe: {targetTimeframe}. Supported: {string.Join(", ", SupportedTimeframes.Keys)}");
        }

        var candleList = candles.ToList();
        if (!candleList.Any())
        {
            return Enumerable.Empty<Candle>();
        }

        // Group candles by their aggregated time bucket
        var grouped = candleList
            .GroupBy(c => RoundTimeToInterval(c.Time, interval))
            .OrderBy(g => g.Key);

        var aggregatedCandles = new List<Candle>();

        foreach (var group in grouped)
        {
            var firstCandle = group.First();
            var groupCandles = group.OrderBy(c => c.Time).ToList();

            var aggregatedCandle = Candle.Create(
                time: group.Key,
                symbol: firstCandle.Symbol,
                exchange: firstCandle.Exchange,
                timeframe: targetTimeframe.ToLowerInvariant(),
                open: groupCandles.First().Open,
                high: groupCandles.Max(c => c.High),
                low: groupCandles.Min(c => c.Low),
                close: groupCandles.Last().Close,
                volume: groupCandles.Sum(c => c.Volume),
                quoteVolume: groupCandles.Any(c => c.QuoteVolume.HasValue)
                    ? groupCandles.Sum(c => c.QuoteVolume ?? 0)
                    : null,
                numberOfTrades: groupCandles.Any(c => c.NumberOfTrades.HasValue)
                    ? groupCandles.Sum(c => c.NumberOfTrades ?? 0)
                    : null
            );

            aggregatedCandles.Add(aggregatedCandle);
        }

        return aggregatedCandles;
    }

    /// <summary>
    /// Aggregates a single candle into a higher timeframe candle
    /// Used for real-time aggregation
    /// </summary>
    public Candle AggregateSingleCandle(Candle sourceCandle, string targetTimeframe)
    {
        if (!SupportedTimeframes.TryGetValue(targetTimeframe.ToLowerInvariant(), out var interval))
        {
            throw new ArgumentException($"Unsupported timeframe: {targetTimeframe}");
        }

        var roundedTime = RoundTimeToInterval(sourceCandle.Time, interval);

        return Candle.Create(
            time: roundedTime,
            symbol: sourceCandle.Symbol,
            exchange: sourceCandle.Exchange,
            timeframe: targetTimeframe.ToLowerInvariant(),
            open: sourceCandle.Open,
            high: sourceCandle.High,
            low: sourceCandle.Low,
            close: sourceCandle.Close,
            volume: sourceCandle.Volume,
            quoteVolume: sourceCandle.QuoteVolume,
            numberOfTrades: sourceCandle.NumberOfTrades
        );
    }

    /// <summary>
    /// Rounds a datetime to the start of the interval
    /// </summary>
    private static DateTime RoundTimeToInterval(DateTime time, TimeSpan interval)
    {
        var ticks = time.Ticks / interval.Ticks;
        return new DateTime(ticks * interval.Ticks, time.Kind);
    }

    /// <summary>
    /// Checks if a timeframe is supported
    /// </summary>
    public static bool IsTimeframeSupported(string timeframe)
    {
        return SupportedTimeframes.ContainsKey(timeframe.ToLowerInvariant());
    }

    /// <summary>
    /// Gets the interval for a timeframe
    /// </summary>
    public static TimeSpan GetInterval(string timeframe)
    {
        if (!SupportedTimeframes.TryGetValue(timeframe.ToLowerInvariant(), out var interval))
        {
            throw new ArgumentException($"Unsupported timeframe: {timeframe}");
        }
        return interval;
    }
}
