using FinChart.Core.Events;
using FinChart.Modules.MarketData.Domain.Entities;
using FinChart.Modules.MarketData.Domain.Events;
using FinChart.Modules.MarketData.Infrastructure.WebSockets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace FinChart.Modules.MarketData.Infrastructure.Connectors;

/// <summary>
/// Binance WebSocket connector for real-time market data
/// </summary>
public class BinanceConnector : BaseWebSocketClient, IExchangeConnector
{
    private readonly ILogger<BinanceConnector> _logger;
    private readonly BinanceOptions _options;
    private readonly IDomainEventDispatcher _eventDispatcher;
    private readonly List<string> _subscribedSymbols = new();

    public BinanceConnector(
        ILogger<BinanceConnector> logger,
        IOptions<BinanceOptions> options,
        IDomainEventDispatcher eventDispatcher)
        : base(logger, "Binance")
    {
        _logger = logger;
        _options = options.Value;
        _eventDispatcher = eventDispatcher;
    }

    protected override string GetWebSocketUri()
    {
        // Binance WebSocket stream endpoint
        return _options.WsEndpoint ?? "wss://stream.binance.com:9443/ws";
    }

    /// <summary>
    /// Subscribes to kline (candlestick) stream for a symbol
    /// </summary>
    public async Task SubscribeToKlines(string symbol, string interval = "1m", CancellationToken cancellationToken = default)
    {
        var streamName = $"{symbol.ToLowerInvariant()}@kline_{interval}";

        if (_subscribedSymbols.Contains(streamName))
        {
            _logger.LogWarning("Already subscribed to {Stream}", streamName);
            return;
        }

        var subscribeMessage = new
        {
            method = "SUBSCRIBE",
            @params = new[] { streamName },
            id = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        var json = JsonSerializer.Serialize(subscribeMessage);
        await SendMessageAsync(json, cancellationToken);

        _subscribedSymbols.Add(streamName);

        _logger.LogInformation("Subscribed to Binance kline stream: {Stream}", streamName);
    }

    /// <summary>
    /// Subscribes to trade stream for a symbol
    /// </summary>
    public async Task SubscribeToTrades(string symbol, CancellationToken cancellationToken = default)
    {
        var streamName = $"{symbol.ToLowerInvariant()}@trade";

        if (_subscribedSymbols.Contains(streamName))
        {
            _logger.LogWarning("Already subscribed to {Stream}", streamName);
            return;
        }

        var subscribeMessage = new
        {
            method = "SUBSCRIBE",
            @params = new[] { streamName },
            id = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        var json = JsonSerializer.Serialize(subscribeMessage);
        await SendMessageAsync(json, cancellationToken);

        _subscribedSymbols.Add(streamName);

        _logger.LogInformation("Subscribed to Binance trade stream: {Stream}", streamName);
    }

    protected override async Task OnMessageReceivedAsync(string message, CancellationToken cancellationToken)
    {
        try
        {
            using var document = JsonDocument.Parse(message);
            var root = document.RootElement;

            // Check if this is a subscription response
            if (root.TryGetProperty("result", out _))
            {
                _logger.LogDebug("Received subscription response from Binance");
                return;
            }

            // Check event type
            if (!root.TryGetProperty("e", out var eventTypeElement))
            {
                return;
            }

            var eventType = eventTypeElement.GetString();

            switch (eventType)
            {
                case "kline":
                    await HandleKlineMessageAsync(root, cancellationToken);
                    break;
                case "trade":
                    await HandleTradeMessageAsync(root, cancellationToken);
                    break;
                default:
                    _logger.LogDebug("Unhandled Binance event type: {EventType}", eventType);
                    break;
            }
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error parsing Binance WebSocket message: {Message}", message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling Binance WebSocket message");
        }
    }

    private async Task HandleKlineMessageAsync(JsonElement root, CancellationToken cancellationToken)
    {
        try
        {
            var symbol = root.GetProperty("s").GetString();
            var kline = root.GetProperty("k");

            var openTime = DateTimeOffset.FromUnixTimeMilliseconds(kline.GetProperty("t").GetInt64()).UtcDateTime;
            var open = decimal.Parse(kline.GetProperty("o").GetString()!);
            var high = decimal.Parse(kline.GetProperty("h").GetString()!);
            var low = decimal.Parse(kline.GetProperty("l").GetString()!);
            var close = decimal.Parse(kline.GetProperty("c").GetString()!);
            var volume = decimal.Parse(kline.GetProperty("v").GetString()!);
            var quoteVolume = decimal.Parse(kline.GetProperty("q").GetString()!);
            var numberOfTrades = kline.GetProperty("n").GetInt32();
            var isComplete = kline.GetProperty("x").GetBoolean();
            var interval = kline.GetProperty("i").GetString()!;

            // Dispatch candle updated event
            var candleEvent = CandleUpdatedEvent.FromCandle(
                symbol: symbol!,
                exchange: "binance",
                timeframe: interval,
                time: openTime,
                open: open,
                high: high,
                low: low,
                close: close,
                volume: volume,
                isComplete: isComplete
            );

            await _eventDispatcher.DispatchAsync(candleEvent, cancellationToken);

            _logger.LogDebug("Binance kline: {Symbol} {Interval} - O:{Open} H:{High} L:{Low} C:{Close} Complete:{IsComplete}",
                symbol, interval, open, high, low, close, isComplete);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling Binance kline message");
        }
    }

    private async Task HandleTradeMessageAsync(JsonElement root, CancellationToken cancellationToken)
    {
        try
        {
            var symbol = root.GetProperty("s").GetString();
            var tradeId = root.GetProperty("t").GetInt64().ToString();
            var time = DateTimeOffset.FromUnixTimeMilliseconds(root.GetProperty("T").GetInt64()).UtcDateTime;
            var price = decimal.Parse(root.GetProperty("p").GetString()!);
            var quantity = decimal.Parse(root.GetProperty("q").GetString()!);
            var isBuyerMaker = root.GetProperty("m").GetBoolean();

            // Dispatch trade received event
            var tradeEvent = TradeReceivedEvent.FromTrade(
                symbol: symbol!,
                exchange: "binance",
                tradeId: tradeId,
                time: time,
                price: price,
                quantity: quantity,
                isBuyerMaker: isBuyerMaker
            );

            await _eventDispatcher.DispatchAsync(tradeEvent, cancellationToken);

            _logger.LogDebug("Binance trade: {Symbol} - Price:{Price} Qty:{Quantity} BuyerMaker:{IsBuyerMaker}",
                symbol, price, quantity, isBuyerMaker);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling Binance trade message");
        }
    }

    /// <summary>
    /// Unsubscribes from kline stream for a symbol
    /// </summary>
    public async Task UnsubscribeFromKlines(string symbol, string interval = "1m", CancellationToken cancellationToken = default)
    {
        var streamName = $"{symbol.ToLowerInvariant()}@kline_{interval}";

        if (!_subscribedSymbols.Contains(streamName))
        {
            _logger.LogWarning("Not subscribed to {Stream}", streamName);
            return;
        }

        var unsubscribeMessage = new
        {
            method = "UNSUBSCRIBE",
            @params = new[] { streamName },
            id = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        await SendMessageAsync(JsonSerializer.Serialize(unsubscribeMessage), cancellationToken);
        _subscribedSymbols.Remove(streamName);

        _logger.LogInformation("Unsubscribed from Binance klines: {Symbol} {Interval}", symbol, interval);
    }

    /// <summary>
    /// Unsubscribes from trade stream for a symbol
    /// </summary>
    public async Task UnsubscribeFromTrades(string symbol, CancellationToken cancellationToken = default)
    {
        var streamName = $"{symbol.ToLowerInvariant()}@trade";

        if (!_subscribedSymbols.Contains(streamName))
        {
            _logger.LogWarning("Not subscribed to {Stream}", streamName);
            return;
        }

        var unsubscribeMessage = new
        {
            method = "UNSUBSCRIBE",
            @params = new[] { streamName },
            id = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        await SendMessageAsync(JsonSerializer.Serialize(unsubscribeMessage), cancellationToken);
        _subscribedSymbols.Remove(streamName);

        _logger.LogInformation("Unsubscribed from Binance trades: {Symbol}", symbol);
    }

    /// <summary>
    /// Disconnects from the WebSocket
    /// </summary>
    public Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        return base.DisconnectAsync();
    }

    protected override Task OnConnectedAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Binance WebSocket connected, ready to subscribe to streams");
        return Task.CompletedTask;
    }

    protected override Task OnDisconnectedAsync(CancellationToken cancellationToken)
    {
        _logger.LogWarning("Binance WebSocket disconnected");
        _subscribedSymbols.Clear();
        return Task.CompletedTask;
    }
}

/// <summary>
/// Configuration options for Binance
/// </summary>
public class BinanceOptions
{
    public string? WsEndpoint { get; set; }
    public string? RestApiEndpoint { get; set; }
}
