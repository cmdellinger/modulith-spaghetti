namespace FinChart.Modules.Notifications.Services;

/// <summary>
/// Service for sending order book notifications via SignalR
/// </summary>
public interface IOrderBookNotificationService
{
    /// <summary>
    /// Sends an order book update for a specific symbol
    /// </summary>
    Task SendOrderBookUpdateAsync<T>(
        string exchange,
        string symbol,
        T orderBookData,
        CancellationToken cancellationToken = default);
}
