using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.Notifications.Hubs;

/// <summary>
/// SignalR hub for real-time order book updates
/// Clients can subscribe to order book updates for specific symbols and exchanges
/// </summary>
public class OrderBookHub : Hub
{
    private readonly ILogger<OrderBookHub> _logger;

    public OrderBookHub(ILogger<OrderBookHub> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Subscribe to order book updates for a specific symbol and exchange
    /// </summary>
    public async Task SubscribeToOrderBook(string exchange, string symbol)
    {
        var groupName = GetOrderBookGroupName(exchange, symbol);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} subscribed to order book: {Exchange} {Symbol}",
            Context.ConnectionId, exchange, symbol);
    }

    /// <summary>
    /// Unsubscribe from order book updates for a specific symbol and exchange
    /// </summary>
    public async Task UnsubscribeFromOrderBook(string exchange, string symbol)
    {
        var groupName = GetOrderBookGroupName(exchange, symbol);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} unsubscribed from order book: {Exchange} {Symbol}",
            Context.ConnectionId, exchange, symbol);
    }

    /// <summary>
    /// Subscribe to multiple order books at once
    /// </summary>
    public async Task SubscribeToOrderBooks(IEnumerable<OrderBookSubscription> subscriptions)
    {
        foreach (var subscription in subscriptions)
        {
            await SubscribeToOrderBook(subscription.Exchange, subscription.Symbol);
        }
    }

    /// <summary>
    /// Unsubscribe from multiple order books at once
    /// </summary>
    public async Task UnsubscribeFromOrderBooks(IEnumerable<OrderBookSubscription> subscriptions)
    {
        foreach (var subscription in subscriptions)
        {
            await UnsubscribeFromOrderBook(subscription.Exchange, subscription.Symbol);
        }
    }

    /// <summary>
    /// Called when a client connects
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected to OrderBookHub: {ConnectionId}", Context.ConnectionId);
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
                "Client disconnected from OrderBookHub with error: {ConnectionId}",
                Context.ConnectionId);
        }
        else
        {
            _logger.LogInformation("Client disconnected from OrderBookHub: {ConnectionId}", Context.ConnectionId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Gets the SignalR group name for an order book subscription
    /// Format: orderbook:{exchange}:{symbol}
    /// </summary>
    public static string GetOrderBookGroupName(string exchange, string symbol)
    {
        return $"orderbook:{exchange.ToLowerInvariant()}:{symbol.ToUpperInvariant()}";
    }
}

/// <summary>
/// Represents an order book subscription
/// </summary>
public record OrderBookSubscription(string Exchange, string Symbol);
