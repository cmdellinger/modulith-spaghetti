using FinChart.Modules.Notifications.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.Notifications.Services;

/// <summary>
/// Service for sending order book notifications via SignalR
/// </summary>
public class OrderBookNotificationService : IOrderBookNotificationService
{
    private readonly IHubContext<OrderBookHub> _hubContext;
    private readonly ILogger<OrderBookNotificationService> _logger;

    public OrderBookNotificationService(
        IHubContext<OrderBookHub> hubContext,
        ILogger<OrderBookNotificationService> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    /// <summary>
    /// Sends an order book update for a specific symbol
    /// </summary>
    public async Task SendOrderBookUpdateAsync<T>(
        string exchange,
        string symbol,
        T orderBookData,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var groupName = OrderBookHub.GetOrderBookGroupName(exchange, symbol);

            await _hubContext.Clients.Group(groupName).SendAsync(
                "ReceiveOrderBookUpdate",
                new
                {
                    exchange,
                    symbol,
                    orderBook = orderBookData,
                    timestamp = DateTimeOffset.UtcNow
                },
                cancellationToken);

            _logger.LogDebug(
                "Sent order book update to group {GroupName}",
                groupName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error sending order book update for {Exchange} {Symbol}",
                exchange, symbol);
        }
    }
}
