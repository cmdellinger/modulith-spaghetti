using FinChart.Core.Events;
using FinChart.Modules.MarketData.Domain.Events;
using FinChart.Modules.Notifications.Services;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.Notifications.EventHandlers;

/// <summary>
/// Event handler that sends SignalR notifications when trades are received
/// This handler runs in parallel with the persistence handler
/// </summary>
public class TradeReceivedNotificationHandler : IDomainEventHandler<TradeReceivedEvent>
{
    private readonly IMarketDataNotificationService _notificationService;
    private readonly ILogger<TradeReceivedNotificationHandler> _logger;

    public TradeReceivedNotificationHandler(
        IMarketDataNotificationService notificationService,
        ILogger<TradeReceivedNotificationHandler> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task HandleAsync(TradeReceivedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            // Create a trade DTO from the event
            var tradeDto = new
            {
                domainEvent.Time,
                domainEvent.Symbol,
                domainEvent.Exchange,
                domainEvent.TradeId,
                domainEvent.Price,
                domainEvent.Quantity,
                domainEvent.IsBuyerMaker,
                Timestamp = DateTimeOffset.UtcNow
            };

            // Send SignalR notification
            await _notificationService.SendTradeUpdateAsync(
                domainEvent.Exchange,
                domainEvent.Symbol,
                tradeDto,
                cancellationToken);

            // Also send price update
            await _notificationService.SendPriceUpdateAsync(
                domainEvent.Exchange,
                domainEvent.Symbol,
                domainEvent.Price,
                cancellationToken);

            _logger.LogDebug(
                "Sent trade update notification: {Exchange} {Symbol} - Price: {Price}, Qty: {Quantity}",
                domainEvent.Exchange, domainEvent.Symbol, domainEvent.Price, domainEvent.Quantity);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending trade update notification");
            // Don't throw - notifications should not fail the main flow
        }
    }
}
