using FinChart.Core.Common.Interfaces;
using FinChart.Modules.MarketData.Domain.Entities;

namespace FinChart.Modules.MarketData.Domain.Repositories;

/// <summary>
/// Repository interface for market data entities
/// </summary>
public interface IMarketDataRepository : IRepository<Candle, long>
{
    /// <summary>
    /// Gets candles for a specific symbol, exchange, and timeframe within a time range
    /// </summary>
    Task<IEnumerable<Candle>> GetCandlesAsync(
        string symbol,
        string exchange,
        string timeframe,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the latest candle for a symbol, exchange, and timeframe
    /// </summary>
    Task<Candle?> GetLatestCandleAsync(
        string symbol,
        string exchange,
        string timeframe,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets or creates a candle for the current time bucket
    /// </summary>
    Task<Candle> GetOrCreateCandleAsync(
        string symbol,
        string exchange,
        string timeframe,
        DateTime time,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a trade to the repository
    /// </summary>
    Task<Trade> AddTradeAsync(Trade trade, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets trades for a specific symbol and exchange within a time range
    /// </summary>
    Task<IEnumerable<Trade>> GetTradesAsync(
        string symbol,
        string exchange,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all distinct symbols across exchanges
    /// </summary>
    Task<IEnumerable<string>> GetSymbolsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets available symbols for a specific exchange
    /// </summary>
    Task<IEnumerable<string>> GetSymbolsByExchangeAsync(
        string exchange,
        CancellationToken cancellationToken = default);
}
