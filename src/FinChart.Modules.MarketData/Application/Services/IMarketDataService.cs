using FinChart.Modules.MarketData.Application.DTOs;

namespace FinChart.Modules.MarketData.Application.Services;

/// <summary>
/// Service interface for market data operations
/// </summary>
public interface IMarketDataService
{
    /// <summary>
    /// Gets candles for a specific symbol, exchange, and timeframe within a date range
    /// </summary>
    Task<IEnumerable<CandleDto>> GetCandlesAsync(
        string symbol,
        string exchange,
        string timeframe,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the latest candle for a specific symbol, exchange, and timeframe
    /// </summary>
    Task<CandleDto?> GetLatestCandleAsync(
        string symbol,
        string exchange,
        string timeframe,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets trades for a specific symbol and exchange within a date range
    /// </summary>
    Task<IEnumerable<TradeDto>> GetTradesAsync(
        string symbol,
        string exchange,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all available symbols across all exchanges
    /// </summary>
    Task<IEnumerable<string>> GetSymbolsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all available symbols for a specific exchange
    /// </summary>
    Task<IEnumerable<string>> GetSymbolsByExchangeAsync(
        string exchange,
        CancellationToken cancellationToken = default);
}
