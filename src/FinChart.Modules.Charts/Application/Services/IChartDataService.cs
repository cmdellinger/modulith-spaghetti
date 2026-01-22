using FinChart.Modules.MarketData.Domain.Entities;

namespace FinChart.Modules.Charts.Application.Services;

/// <summary>
/// Service interface for retrieving and aggregating chart data
/// </summary>
public interface IChartDataService
{
    /// <summary>
    /// Gets candles for a symbol in the requested timeframe
    /// </summary>
    Task<IEnumerable<Candle>> GetCandlesAsync(
        string symbol,
        string exchange,
        string timeframe,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the latest candle for a symbol and timeframe
    /// </summary>
    Task<Candle?> GetLatestCandleAsync(
        string symbol,
        string exchange,
        string timeframe,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets available symbols from the database
    /// </summary>
    Task<IEnumerable<string>> GetAvailableSymbolsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets available symbols for a specific exchange
    /// </summary>
    Task<IEnumerable<string>> GetAvailableSymbolsByExchangeAsync(
        string exchange,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets supported timeframes
    /// </summary>
    IEnumerable<string> GetSupportedTimeframes();
}
