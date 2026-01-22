using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.Notifications.Hubs;

/// <summary>
/// SignalR hub for real-time market data updates
/// </summary>
public class MarketDataHub : Hub
{
    private readonly ILogger<MarketDataHub> _logger;

    public MarketDataHub(ILogger<MarketDataHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Subscribe to candle updates for a specific symbol
    /// </summary>
    public async Task SubscribeToSymbol(string exchange, string symbol, string timeframe)
    {
        var groupName = GetCandleGroupName(exchange, symbol, timeframe);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} subscribed to {Exchange} {Symbol} {Timeframe}",
            Context.ConnectionId, exchange, symbol, timeframe);
    }

    /// <summary>
    /// Unsubscribe from candle updates for a specific symbol
    /// </summary>
    public async Task UnsubscribeFromSymbol(string exchange, string symbol, string timeframe)
    {
        var groupName = GetCandleGroupName(exchange, symbol, timeframe);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} unsubscribed from {Exchange} {Symbol} {Timeframe}",
            Context.ConnectionId, exchange, symbol, timeframe);
    }

    /// <summary>
    /// Subscribe to trade updates for a specific symbol
    /// </summary>
    public async Task SubscribeToTrades(string exchange, string symbol)
    {
        var groupName = GetTradeGroupName(exchange, symbol);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} subscribed to trades for {Exchange} {Symbol}",
            Context.ConnectionId, exchange, symbol);
    }

    /// <summary>
    /// Unsubscribe from trade updates for a specific symbol
    /// </summary>
    public async Task UnsubscribeFromTrades(string exchange, string symbol)
    {
        var groupName = GetTradeGroupName(exchange, symbol);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} unsubscribed from trades for {Exchange} {Symbol}",
            Context.ConnectionId, exchange, symbol);
    }

    /// <summary>
    /// Subscribe to price updates for a specific symbol
    /// </summary>
    public async Task SubscribeToPrice(string exchange, string symbol)
    {
        var groupName = GetPriceGroupName(exchange, symbol);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} subscribed to price for {Exchange} {Symbol}",
            Context.ConnectionId, exchange, symbol);
    }

    /// <summary>
    /// Unsubscribe from price updates for a specific symbol
    /// </summary>
    public async Task UnsubscribeFromPrice(string exchange, string symbol)
    {
        var groupName = GetPriceGroupName(exchange, symbol);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} unsubscribed from price for {Exchange} {Symbol}",
            Context.ConnectionId, exchange, symbol);
    }

    #region Helper Methods

    public static string GetCandleGroupName(string exchange, string symbol, string timeframe)
    {
        return $"candles:{exchange.ToLowerInvariant()}:{symbol.ToUpperInvariant()}:{timeframe.ToLowerInvariant()}";
    }

    public static string GetTradeGroupName(string exchange, string symbol)
    {
        return $"trades:{exchange.ToLowerInvariant()}:{symbol.ToUpperInvariant()}";
    }

    public static string GetPriceGroupName(string exchange, string symbol)
    {
        return $"price:{exchange.ToLowerInvariant()}:{symbol.ToUpperInvariant()}";
    }

    #endregion
}
