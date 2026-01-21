namespace FinChart.Modules.MarketData.Infrastructure.Connectors;

/// <summary>
/// Interface for exchange WebSocket connectors
/// </summary>
public interface IExchangeConnector
{
    /// <summary>
    /// Gets whether the connector is currently connected
    /// </summary>
    bool IsConnected { get; }

    /// <summary>
    /// Connects to the exchange WebSocket API
    /// </summary>
    Task ConnectAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Disconnects from the exchange WebSocket API
    /// </summary>
    Task DisconnectAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Subscribes to kline/candle data for a symbol
    /// </summary>
    Task SubscribeToKlines(string symbol, string interval = "1m", CancellationToken cancellationToken = default);

    /// <summary>
    /// Subscribes to trade data for a symbol
    /// </summary>
    Task SubscribeToTrades(string symbol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Unsubscribes from kline data for a symbol
    /// </summary>
    Task UnsubscribeFromKlines(string symbol, string interval = "1m", CancellationToken cancellationToken = default);

    /// <summary>
    /// Unsubscribes from trade data for a symbol
    /// </summary>
    Task UnsubscribeFromTrades(string symbol, CancellationToken cancellationToken = default);
}
