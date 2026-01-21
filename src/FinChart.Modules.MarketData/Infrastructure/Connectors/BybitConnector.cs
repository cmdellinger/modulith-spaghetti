using FinChart.Core.Events;
using FinChart.Modules.MarketData.Domain.Events;
using FinChart.Modules.MarketData.Infrastructure.WebSockets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace FinChart.Modules.MarketData.Infrastructure.Connectors;

/// <summary>
/// Bybit V5 WebSocket connector for real-time market data
/// </summary>
public class BybitConnector : BaseWebSocketClient, IExchangeConnector
{
    private readonly ILogger<BybitConnector> _logger;
    private readonly BybitOptions _options;
    private readonly IDomainEventDispatcher _eventDispatcher;
    private readonly List<string> _subscribedTopics = new();

    public BybitConnector(
        ILogger<BybitConnector> logger,
        IOptions<BybitOptions> options,
        IDomainEventDispatcher eventDispatcher)
        : base(logger, "Bybit")
    {
        _logger = logger;
        _options = options.Value;
        _eventDispatcher = eventDispatcher;
    }

    protected override string GetWebSocketUri()
    {
        // Bybit V5 public linear WebSocket endpoint
        return _options.WsEndpoint ?? "wss://stream.bybit.com/v5/public/linear";
    }

    /// <summary>
    /// Subscribes to kline stream for a symbol
    /// </summary>
    public async Task SubscribeToKlines(string symbol, string interval = "1", CancellationToken cancellationToken = default)
    {
        var topic = $"kline.{interval}.{symbol}";

        if (_subscribedTopics.Contains(topic))
        {
            _logger.LogWarning("Already subscribed to {Topic}", topic);
            return;
        }

        var subscribeMessage = new
        {
            op = "subscribe",
            args = new[] { topic }
        };

        var json = JsonSerializer.Serialize(subscribeMessage);
        await SendMessageAsync(json, cancellationToken);

        _subscribedTopics.Add(topic);

        _logger.LogInformation("Subscribed to Bybit kline stream: {Topic}", topic);
    }

    /// <summary>
    /// Subscribes to trade stream for a symbol
    /// </summary>
    public async Task SubscribeToTrades(string symbol, CancellationToken cancellationToken = default)
    {
        var topic = $"publicTrade.{symbol}";

        if (_subscribedTopics.Contains(topic))
        {
            _logger.LogWarning("Already subscribed to {Topic}", topic);
            return;
        }

        var subscribeMessage = new
        {
            op = "subscribe",
            args = new[] { topic }
        };

        var json = JsonSerializer.Serialize(subscribeMessage);
        await SendMessageAsync(json, cancellationToken);

        _subscribedTopics.Add(topic);

        _logger.LogInformation("Subscribed to Bybit trade stream: {Topic}", topic);
    }

    protected override async Task OnMessageReceivedAsync(string message, CancellationToken cancellationToken)
    {
        try
        {
            using var document = JsonDocument.Parse(message);
            var root = document.RootElement;

            // Check for ping/pong
            if (root.TryGetProperty("op", out var opElement) && opElement.GetString() == "ping")
            {
                await HandlePingAsync(cancellationToken);
                return;
            }

            // Check for subscription response
            if (root.TryGetProperty("success", out _))
            {
                _logger.LogDebug("Received subscription response from Bybit");
                return;
            }

            // Handle data messages
            if (!root.TryGetProperty("topic", out var topicElement))
            {
                return;
            }

            var topic = topicElement.GetString();

            if (topic?.StartsWith("kline.") == true)
            {
                await HandleKlineMessageAsync(root, cancellationToken);
            }
            else if (topic?.StartsWith("publicTrade.") == true)
            {
                await HandleTradeMessageAsync(root, cancellationToken);
            }
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error parsing Bybit WebSocket message: {Message}", message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling Bybit WebSocket message");
        }
    }

    private async Task HandlePingAsync(CancellationToken cancellationToken)
    {
        var pongMessage = JsonSerializer.Serialize(new { op = "pong" });
        await SendMessageAsync(pongMessage, cancellationToken);
        _logger.LogDebug("Sent pong to Bybit");
    }

    private async Task HandleKlineMessageAsync(JsonElement root, CancellationToken cancellationToken)
    {
        try
        {
            var topic = root.GetProperty("topic").GetString();
            var topicParts = topic!.Split('.');
            var interval = topicParts[1]; // Extract interval from topic
            var symbol = topicParts[2]; // Extract symbol from topic

            var dataArray = root.GetProperty("data");
            foreach (var klineElement in dataArray.EnumerateArray())
            {
                var startTime = DateTimeOffset.FromUnixTimeMilliseconds(klineElement.GetProperty("start").GetInt64()).UtcDateTime;
                var open = decimal.Parse(klineElement.GetProperty("open").GetString()!);
                var high = decimal.Parse(klineElement.GetProperty("high").GetString()!);
                var low = decimal.Parse(klineElement.GetProperty("low").GetString()!);
                var close = decimal.Parse(klineElement.GetProperty("close").GetString()!);
                var volume = decimal.Parse(klineElement.GetProperty("volume").GetString()!);
                var confirm = klineElement.GetProperty("confirm").GetBoolean();

                // Map Bybit interval to standard format
                var timeframe = MapBybitInterval(interval);

                // Dispatch candle updated event
                var candleEvent = CandleUpdatedEvent.FromCandle(
                    symbol: symbol,
                    exchange: "bybit",
                    timeframe: timeframe,
                    time: startTime,
                    open: open,
                    high: high,
                    low: low,
                    close: close,
                    volume: volume,
                    isComplete: confirm
                );

                await _eventDispatcher.DispatchAsync(candleEvent, cancellationToken);

                _logger.LogDebug("Bybit kline: {Symbol} {Interval} - O:{Open} H:{High} L:{Low} C:{Close} Complete:{Confirm}",
                    symbol, timeframe, open, high, low, close, confirm);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling Bybit kline message");
        }
    }

    private async Task HandleTradeMessageAsync(JsonElement root, CancellationToken cancellationToken)
    {
        try
        {
            var topic = root.GetProperty("topic").GetString();
            var symbol = topic!.Split('.')[1];

            var dataArray = root.GetProperty("data");
            foreach (var tradeElement in dataArray.EnumerateArray())
            {
                var tradeId = tradeElement.GetProperty("i").GetString()!;
                var time = DateTimeOffset.FromUnixTimeMilliseconds(tradeElement.GetProperty("T").GetInt64()).UtcDateTime;
                var price = decimal.Parse(tradeElement.GetProperty("p").GetString()!);
                var quantity = decimal.Parse(tradeElement.GetProperty("v").GetString()!);
                var side = tradeElement.GetProperty("S").GetString();
                var isBuyerMaker = side == "Sell";

                // Dispatch trade received event
                var tradeEvent = TradeReceivedEvent.FromTrade(
                    symbol: symbol,
                    exchange: "bybit",
                    tradeId: tradeId,
                    time: time,
                    price: price,
                    quantity: quantity,
                    isBuyerMaker: isBuyerMaker
                );

                await _eventDispatcher.DispatchAsync(tradeEvent, cancellationToken);

                _logger.LogDebug("Bybit trade: {Symbol} - Price:{Price} Qty:{Quantity} Side:{Side}",
                    symbol, price, quantity, side);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling Bybit trade message");
        }
    }

    private string MapBybitInterval(string bybitInterval)
    {
        // Bybit uses: 1, 3, 5, 15, 30, 60, 120, 240, 360, 720, D, W, M
        return bybitInterval switch
        {
            "1" => "1m",
            "3" => "3m",
            "5" => "5m",
            "15" => "15m",
            "30" => "30m",
            "60" => "1h",
            "120" => "2h",
            "240" => "4h",
            "360" => "6h",
            "720" => "12h",
            "D" => "1d",
            "W" => "1w",
            "M" => "1M",
            _ => bybitInterval
        };
    }

    /// <summary>
    /// Unsubscribes from kline stream for a symbol
    /// </summary>
    public async Task UnsubscribeFromKlines(string symbol, string interval = "1m", CancellationToken cancellationToken = default)
    {
        var topic = $"kline.{interval}.{symbol.ToUpperInvariant()}";

        if (!_subscribedTopics.Contains(topic))
        {
            _logger.LogWarning("Not subscribed to {Topic}", topic);
            return;
        }

        var unsubscribeMessage = new
        {
            op = "unsubscribe",
            args = new[] { topic }
        };

        await SendMessageAsync(JsonSerializer.Serialize(unsubscribeMessage), cancellationToken);
        _subscribedTopics.Remove(topic);

        _logger.LogInformation("Unsubscribed from Bybit klines: {Symbol} {Interval}", symbol, interval);
    }

    /// <summary>
    /// Unsubscribes from trade stream for a symbol
    /// </summary>
    public async Task UnsubscribeFromTrades(string symbol, CancellationToken cancellationToken = default)
    {
        var topic = $"publicTrade.{symbol.ToUpperInvariant()}";

        if (!_subscribedTopics.Contains(topic))
        {
            _logger.LogWarning("Not subscribed to {Topic}", topic);
            return;
        }

        var unsubscribeMessage = new
        {
            op = "unsubscribe",
            args = new[] { topic }
        };

        await SendMessageAsync(JsonSerializer.Serialize(unsubscribeMessage), cancellationToken);
        _subscribedTopics.Remove(topic);

        _logger.LogInformation("Unsubscribed from Bybit trades: {Symbol}", symbol);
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
        _logger.LogInformation("Bybit WebSocket connected, ready to subscribe to streams");
        return Task.CompletedTask;
    }

    protected override Task OnDisconnectedAsync(CancellationToken cancellationToken)
    {
        _logger.LogWarning("Bybit WebSocket disconnected");
        _subscribedTopics.Clear();
        return Task.CompletedTask;
    }
}

/// <summary>
/// Configuration options for Bybit
/// </summary>
public class BybitOptions
{
    public string? WsEndpoint { get; set; }
    public string? RestApiEndpoint { get; set; }
}
