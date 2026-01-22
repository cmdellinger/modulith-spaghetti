using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.Notifications.Hubs;

/// <summary>
/// SignalR hub for real-time chart updates with timeframe aggregation
/// Clients can subscribe to specific symbols, exchanges, and timeframes
/// </summary>
public class ChartHub : Hub
{
    private readonly ILogger<ChartHub> _logger;

    public ChartHub(ILogger<ChartHub> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Subscribe to chart updates for a specific symbol, exchange, and timeframe
    /// </summary>
    public async Task SubscribeToChart(string exchange, string symbol, string timeframe)
    {
        var groupName = GetChartGroupName(exchange, symbol, timeframe);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} subscribed to chart: {Exchange} {Symbol} {Timeframe}",
            Context.ConnectionId, exchange, symbol, timeframe);
    }

    /// <summary>
    /// Unsubscribe from chart updates for a specific symbol, exchange, and timeframe
    /// </summary>
    public async Task UnsubscribeFromChart(string exchange, string symbol, string timeframe)
    {
        var groupName = GetChartGroupName(exchange, symbol, timeframe);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} unsubscribed from chart: {Exchange} {Symbol} {Timeframe}",
            Context.ConnectionId, exchange, symbol, timeframe);
    }

    /// <summary>
    /// Subscribe to multiple charts at once
    /// </summary>
    public async Task SubscribeToCharts(IEnumerable<ChartSubscription> subscriptions)
    {
        foreach (var subscription in subscriptions)
        {
            await SubscribeToChart(subscription.Exchange, subscription.Symbol, subscription.Timeframe);
        }
    }

    /// <summary>
    /// Unsubscribe from multiple charts at once
    /// </summary>
    public async Task UnsubscribeFromCharts(IEnumerable<ChartSubscription> subscriptions)
    {
        foreach (var subscription in subscriptions)
        {
            await UnsubscribeFromChart(subscription.Exchange, subscription.Symbol, subscription.Timeframe);
        }
    }

    /// <summary>
    /// Called when a client connects
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected to ChartHub: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Called when a client disconnects
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (exception != null)
        {
            _logger.LogWarning(exception,
                "Client disconnected from ChartHub with error: {ConnectionId}",
                Context.ConnectionId);
        }
        else
        {
            _logger.LogInformation("Client disconnected from ChartHub: {ConnectionId}", Context.ConnectionId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Gets the SignalR group name for a chart subscription
    /// Format: chart:{exchange}:{symbol}:{timeframe}
    /// </summary>
    public static string GetChartGroupName(string exchange, string symbol, string timeframe)
    {
        return $"chart:{exchange.ToLowerInvariant()}:{symbol.ToUpperInvariant()}:{timeframe.ToLowerInvariant()}";
    }
}

/// <summary>
/// Represents a chart subscription
/// </summary>
public record ChartSubscription(string Exchange, string Symbol, string Timeframe);
