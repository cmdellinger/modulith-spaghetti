using FinChart.Core.Events;
using FinChart.Modules.MarketData.Domain.Events;
using FinChart.Modules.Notifications.Services;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.Notifications.EventHandlers;

/// <summary>
/// Event handler that sends SignalR notifications when candles are updated
/// This handler runs in parallel with the persistence handler
/// </summary>
public class CandleUpdatedNotificationHandler : IDomainEventHandler<CandleUpdatedEvent>
{
    private readonly IMarketDataNotificationService _notificationService;
    private readonly ILogger<CandleUpdatedNotificationHandler> _logger;

    public CandleUpdatedNotificationHandler(
        IMarketDataNotificationService notificationService,
        ILogger<CandleUpdatedNotificationHandler> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task HandleAsync(CandleUpdatedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            // Create a candle DTO from the event
            var candleDto = new
            {
                domainEvent.Time,
                domainEvent.Symbol,
                domainEvent.Exchange,
                domainEvent.Timeframe,
                domainEvent.Open,
                domainEvent.High,
                domainEvent.Low,
                domainEvent.Close,
                domainEvent.Volume,
                domainEvent.IsComplete,
                Timestamp = DateTimeOffset.UtcNow
            };

            // Send SignalR notification
            await _notificationService.SendCandleUpdateAsync(
                domainEvent.Exchange,
                domainEvent.Symbol,
                domainEvent.Timeframe,
                candleDto,
                cancellationToken);

            // Also send price update
            await _notificationService.SendPriceUpdateAsync(
                domainEvent.Exchange,
                domainEvent.Symbol,
                domainEvent.Close,
                cancellationToken);

            _logger.LogDebug(
                "Sent candle update notification: {Exchange} {Symbol} {Timeframe} at {Price}",
                domainEvent.Exchange, domainEvent.Symbol, domainEvent.Timeframe, domainEvent.Close);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending candle update notification");
            // Don't throw - notifications should not fail the main flow
        }
    }
}
