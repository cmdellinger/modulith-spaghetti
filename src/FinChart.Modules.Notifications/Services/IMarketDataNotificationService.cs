namespace FinChart.Modules.Notifications.Services;

/// <summary>
/// Interface for sending market data notifications to connected clients
/// </summary>
public interface IMarketDataNotificationService
{
    /// <summary>
    /// Sends a candle update to subscribed clients
    /// </summary>
    Task SendCandleUpdateAsync<T>(string exchange, string symbol, string timeframe, T candle, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a trade update to subscribed clients
    /// </summary>
    Task SendTradeUpdateAsync<T>(string exchange, string symbol, T trade, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a price update to subscribed clients
    /// </summary>
    Task SendPriceUpdateAsync(string exchange, string symbol, decimal price, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends multiple candle updates in batch
    /// </summary>
    Task SendCandlesBatchAsync<T>(string exchange, string symbol, string timeframe, IEnumerable<T> candles, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends multiple trade updates in batch
    /// </summary>
    Task SendTradesBatchAsync<T>(string exchange, string symbol, IEnumerable<T> trades, CancellationToken cancellationToken = default);
}
