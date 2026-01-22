using FinChart.Modules.Notifications.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.Notifications.Services;

/// <summary>
/// Service for sending chart notifications via SignalR
/// </summary>
public class ChartNotificationService : IChartNotificationService
{
    private readonly IHubContext<ChartHub> _hubContext;
    private readonly ILogger<ChartNotificationService> _logger;

    public ChartNotificationService(
        IHubContext<ChartHub> hubContext,
        ILogger<ChartNotificationService> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    /// <summary>
    /// Sends a chart update for a specific timeframe
    /// </summary>
    public async Task SendChartUpdateAsync<T>(
        string exchange,
        string symbol,
        string timeframe,
        T candleData,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var groupName = ChartHub.GetChartGroupName(exchange, symbol, timeframe);

            await _hubContext.Clients.Group(groupName).SendAsync(
                "ReceiveChartUpdate",
                new
                {
                    exchange,
                    symbol,
                    timeframe,
                    candle = candleData,
                    timestamp = DateTimeOffset.UtcNow
                },
                cancellationToken);

            _logger.LogDebug(
                "Sent chart update to group {GroupName}",
                groupName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error sending chart update for {Exchange} {Symbol} {Timeframe}",
                exchange, symbol, timeframe);
        }
    }

    /// <summary>
    /// Sends chart updates for multiple timeframes
    /// </summary>
    public async Task SendChartUpdatesAsync<T>(
        string exchange,
        string symbol,
        Dictionary<string, T> timeframeCandleData,
        CancellationToken cancellationToken = default)
    {
        var tasks = timeframeCandleData.Select(kvp =>
            SendChartUpdateAsync(exchange, symbol, kvp.Key, kvp.Value, cancellationToken));

        await Task.WhenAll(tasks);
    }
}
