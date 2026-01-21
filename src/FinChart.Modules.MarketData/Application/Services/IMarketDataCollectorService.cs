namespace FinChart.Modules.MarketData.Application.Services;

/// <summary>
/// Service interface for managing market data collection from exchanges
/// </summary>
public interface IMarketDataCollectorService
{
    /// <summary>
    /// Starts collecting data from all configured exchanges
    /// </summary>
    Task StartAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops collecting data from all exchanges
    /// </summary>
    Task StopAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Subscribes to kline/candle data for a specific symbol on an exchange
    /// </summary>
    Task SubscribeToKlinesAsync(
        string exchange,
        string symbol,
        string interval = "1m",
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Subscribes to trade data for a specific symbol on an exchange
    /// </summary>
    Task SubscribeToTradesAsync(
        string exchange,
        string symbol,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Unsubscribes from kline data for a specific symbol on an exchange
    /// </summary>
    Task UnsubscribeFromKlinesAsync(
        string exchange,
        string symbol,
        string interval = "1m",
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Unsubscribes from trade data for a specific symbol on an exchange
    /// </summary>
    Task UnsubscribeFromTradesAsync(
        string exchange,
        string symbol,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the connection status for a specific exchange
    /// </summary>
    bool IsConnected(string exchange);
}
