using FinChart.Modules.Notifications.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.Notifications.Services;

/// <summary>
/// Service for sending market data notifications via SignalR
/// </summary>
public class MarketDataNotificationService : IMarketDataNotificationService
{
    private readonly IHubContext<MarketDataHub> _hubContext;
    private readonly ILogger<MarketDataNotificationService> _logger;

    public MarketDataNotificationService(
        IHubContext<MarketDataHub> hubContext,
        ILogger<MarketDataNotificationService> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task SendCandleUpdateAsync<T>(
        string exchange,
        string symbol,
        string timeframe,
        T candle,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var groupName = MarketDataHub.GetCandleGroupName(exchange, symbol, timeframe);
            await _hubContext.Clients.Group(groupName).SendAsync(
                "ReceiveCandleUpdate",
                new
                {
                    exchange,
                    symbol,
                    timeframe,
                    candle
                },
                cancellationToken);

            _logger.LogDebug(
                "Sent candle update to group {GroupName}",
                groupName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error sending candle update for {Exchange} {Symbol} {Timeframe}",
                exchange, symbol, timeframe);
        }
    }

    public async Task SendTradeUpdateAsync<T>(
        string exchange,
        string symbol,
        T trade,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var groupName = MarketDataHub.GetTradeGroupName(exchange, symbol);
            await _hubContext.Clients.Group(groupName).SendAsync(
                "ReceiveTradeUpdate",
                new
                {
                    exchange,
                    symbol,
                    trade
                },
                cancellationToken);

            _logger.LogDebug(
                "Sent trade update to group {GroupName}",
                groupName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error sending trade update for {Exchange} {Symbol}",
                exchange, symbol);
        }
    }

    public async Task SendPriceUpdateAsync(
        string exchange,
        string symbol,
        decimal price,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var groupName = MarketDataHub.GetPriceGroupName(exchange, symbol);
            await _hubContext.Clients.Group(groupName).SendAsync(
                "ReceivePriceUpdate",
                new
                {
                    exchange,
                    symbol,
                    price,
                    timestamp = DateTimeOffset.UtcNow
                },
                cancellationToken);

            _logger.LogDebug(
                "Sent price update to group {GroupName}: {Price}",
                groupName, price);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error sending price update for {Exchange} {Symbol}",
                exchange, symbol);
        }
    }

    public async Task SendCandlesBatchAsync<T>(
        string exchange,
        string symbol,
        string timeframe,
        IEnumerable<T> candles,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var groupName = MarketDataHub.GetCandleGroupName(exchange, symbol, timeframe);
            await _hubContext.Clients.Group(groupName).SendAsync(
                "ReceiveCandlesBatch",
                new
                {
                    exchange,
                    symbol,
                    timeframe,
                    candles
                },
                cancellationToken);

            _logger.LogDebug(
                "Sent {Count} candles batch to group {GroupName}",
                candles.Count(), groupName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error sending candles batch for {Exchange} {Symbol} {Timeframe}",
                exchange, symbol, timeframe);
        }
    }

    public async Task SendTradesBatchAsync<T>(
        string exchange,
        string symbol,
        IEnumerable<T> trades,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var groupName = MarketDataHub.GetTradeGroupName(exchange, symbol);
            await _hubContext.Clients.Group(groupName).SendAsync(
                "ReceiveTradesBatch",
                new
                {
                    exchange,
                    symbol,
                    trades
                },
                cancellationToken);

            _logger.LogDebug(
                "Sent {Count} trades batch to group {GroupName}",
                trades.Count(), groupName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error sending trades batch for {Exchange} {Symbol}",
                exchange, symbol);
        }
    }
}
