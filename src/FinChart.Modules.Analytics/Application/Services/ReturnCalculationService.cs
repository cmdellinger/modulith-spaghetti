using FinChart.Modules.MarketData.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.Analytics.Application.Services;

/// <summary>
/// Service for calculating cryptocurrency returns from anchor points
/// </summary>
public class ReturnCalculationService : IReturnCalculationService
{
    private readonly IMarketDataRepository _marketDataRepository;
    private readonly ILogger<ReturnCalculationService> _logger;

    public ReturnCalculationService(
        IMarketDataRepository marketDataRepository,
        ILogger<ReturnCalculationService> logger)
    {
        _marketDataRepository = marketDataRepository;
        _logger = logger;
    }

    public decimal CalculateReturn(decimal anchorPrice, decimal currentPrice)
    {
        if (anchorPrice <= 0)
            throw new ArgumentException("Anchor price must be positive", nameof(anchorPrice));

        return ((currentPrice - anchorPrice) / anchorPrice) * 100;
    }

    public async Task<decimal?> CalculateReturnForSymbolAsync(
        string symbol,
        string exchange,
        DateTime anchorTime,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Get candle at anchor time (or closest after)
            var anchorCandle = await GetCandleAtTimeAsync(symbol, exchange, anchorTime, cancellationToken);
            if (anchorCandle == null)
            {
                _logger.LogWarning("No candle found at anchor time for {Symbol} {Exchange}", symbol, exchange);
                return null;
            }

            // Get latest candle
            var latestCandle = await _marketDataRepository.GetLatestCandleAsync(
                symbol, exchange, "1m", cancellationToken);

            if (latestCandle == null)
            {
                _logger.LogWarning("No latest candle found for {Symbol} {Exchange}", symbol, exchange);
                return null;
            }

            return CalculateReturn(anchorCandle.Close, latestCandle.Close);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating return for {Symbol} {Exchange}", symbol, exchange);
            return null;
        }
    }

    public async Task<Dictionary<string, decimal>> CalculateReturnsForSymbolsAsync(
        IEnumerable<string> symbols,
        string exchange,
        DateTime anchorTime,
        CancellationToken cancellationToken = default)
    {
        var returns = new Dictionary<string, decimal>();

        foreach (var symbol in symbols)
        {
            var returnValue = await CalculateReturnForSymbolAsync(symbol, exchange, anchorTime, cancellationToken);
            if (returnValue.HasValue)
            {
                returns[symbol] = returnValue.Value;
            }
        }

        return returns;
    }

    private async Task<FinChart.Modules.MarketData.Domain.Entities.Candle?> GetCandleAtTimeAsync(
        string symbol,
        string exchange,
        DateTime time,
        CancellationToken cancellationToken)
    {
        // Get candles around the anchor time
        var candles = await _marketDataRepository.GetCandlesAsync(
            symbol,
            exchange,
            "1m",
            time.AddMinutes(-5),
            time.AddMinutes(5),
            cancellationToken);

        // Return the candle closest to the anchor time
        return candles
            .OrderBy(c => Math.Abs((c.Time - time).TotalSeconds))
            .FirstOrDefault();
    }
}
