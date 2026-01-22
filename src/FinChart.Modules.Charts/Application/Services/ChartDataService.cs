using FinChart.Modules.Charts.Domain.Services;
using FinChart.Modules.MarketData.Domain.Entities;
using FinChart.Modules.MarketData.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.Charts.Application.Services;

/// <summary>
/// Application service for retrieving and aggregating chart data
/// </summary>
public class ChartDataService : IChartDataService
{
    private readonly IMarketDataRepository _marketDataRepository;
    private readonly CandleAggregationService _aggregationService;
    private readonly ILogger<ChartDataService> _logger;

    public ChartDataService(
        IMarketDataRepository marketDataRepository,
        CandleAggregationService aggregationService,
        ILogger<ChartDataService> logger)
    {
        _marketDataRepository = marketDataRepository;
        _aggregationService = aggregationService;
        _logger = logger;
    }

    /// <summary>
    /// Gets candles for a symbol in the requested timeframe
    /// If the timeframe is not 1m, aggregates from 1m candles
    /// </summary>
    public async Task<IEnumerable<Candle>> GetCandlesAsync(
        string symbol,
        string exchange,
        string timeframe,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        if (!CandleAggregationService.IsTimeframeSupported(timeframe))
        {
            throw new ArgumentException($"Unsupported timeframe: {timeframe}");
        }

        _logger.LogDebug(
            "Getting candles for {Symbol} {Exchange} {Timeframe} from {From} to {To}",
            symbol, exchange, timeframe, from, to);

        // If requesting 1m candles, get directly from database
        if (timeframe.ToLowerInvariant() == "1m")
        {
            return await _marketDataRepository.GetCandlesAsync(
                symbol, exchange, timeframe, from, to, cancellationToken);
        }

        // For higher timeframes, aggregate from 1m candles
        var oneMinCandles = await _marketDataRepository.GetCandlesAsync(
            symbol, exchange, "1m", from, to, cancellationToken);

        var aggregatedCandles = _aggregationService.AggregateCandles(
            oneMinCandles, timeframe);

        _logger.LogDebug(
            "Aggregated {Count} 1m candles into {AggregatedCount} {Timeframe} candles",
            oneMinCandles.Count(), aggregatedCandles.Count(), timeframe);

        return aggregatedCandles;
    }

    /// <summary>
    /// Gets the latest candle for a symbol and timeframe
    /// </summary>
    public async Task<Candle?> GetLatestCandleAsync(
        string symbol,
        string exchange,
        string timeframe,
        CancellationToken cancellationToken = default)
    {
        if (!CandleAggregationService.IsTimeframeSupported(timeframe))
        {
            throw new ArgumentException($"Unsupported timeframe: {timeframe}");
        }

        // If requesting 1m candles, get directly from database
        if (timeframe.ToLowerInvariant() == "1m")
        {
            return await _marketDataRepository.GetLatestCandleAsync(
                symbol, exchange, timeframe, cancellationToken);
        }

        // For higher timeframes, aggregate from recent 1m candles
        var interval = CandleAggregationService.GetInterval(timeframe);
        var to = DateTime.UtcNow;
        var from = to - interval * 2; // Get enough data for at least one aggregated candle

        var oneMinCandles = await _marketDataRepository.GetCandlesAsync(
            symbol, exchange, "1m", from, to, cancellationToken);

        if (!oneMinCandles.Any())
        {
            return null;
        }

        var aggregatedCandles = _aggregationService.AggregateCandles(
            oneMinCandles, timeframe);

        return aggregatedCandles.LastOrDefault();
    }

    /// <summary>
    /// Gets available symbols from the database
    /// </summary>
    public async Task<IEnumerable<string>> GetAvailableSymbolsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _marketDataRepository.GetSymbolsAsync(cancellationToken);
    }

    /// <summary>
    /// Gets available symbols for a specific exchange
    /// </summary>
    public async Task<IEnumerable<string>> GetAvailableSymbolsByExchangeAsync(
        string exchange,
        CancellationToken cancellationToken = default)
    {
        return await _marketDataRepository.GetSymbolsByExchangeAsync(exchange, cancellationToken);
    }

    /// <summary>
    /// Gets supported timeframes
    /// </summary>
    public IEnumerable<string> GetSupportedTimeframes()
    {
        return CandleAggregationService.SupportedTimeframes.Keys;
    }
}
