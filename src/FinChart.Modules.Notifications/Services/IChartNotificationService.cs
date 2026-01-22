namespace FinChart.Modules.Notifications.Services;

/// <summary>
/// Service for sending chart notifications via SignalR with timeframe aggregation
/// </summary>
public interface IChartNotificationService
{
    /// <summary>
    /// Sends a chart update for a specific timeframe
    /// </summary>
    Task SendChartUpdateAsync<T>(
        string exchange,
        string symbol,
        string timeframe,
        T candleData,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends chart updates for multiple timeframes
    /// </summary>
    Task SendChartUpdatesAsync<T>(
        string exchange,
        string symbol,
        Dictionary<string, T> timeframeCandleData,
        CancellationToken cancellationToken = default);
}
