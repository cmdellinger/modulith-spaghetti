using FinChart.Core.Events;
using FinChart.Modules.MarketData.Domain.Events;
using FinChart.Modules.MarketData.Infrastructure.WebSockets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace FinChart.Modules.MarketData.Infrastructure.Connectors;

/// <summary>
/// Coinbase WebSocket connector for real-time market data
/// </summary>
public class CoinbaseConnector : BaseWebSocketClient, IExchangeConnector
{
    private readonly ILogger<CoinbaseConnector> _logger;
    private readonly CoinbaseOptions _options;
    private readonly IDomainEventDispatcher _eventDispatcher;
    private readonly List<string> _subscribedProducts = new();
    private readonly Dictionary<string, decimal> _lastPrices = new();

    public CoinbaseConnector(
        ILogger<CoinbaseConnector> logger,
        IOptions<CoinbaseOptions> options,
        IDomainEventDispatcher eventDispatcher)
        : base(logger, "Coinbase")
    {
        _logger = logger;
        _options = options.Value;
        _eventDispatcher = eventDispatcher;
    }

    protected override string GetWebSocketUri()
    {
        // Coinbase WebSocket endpoint
        return _options.WsEndpoint ?? "wss://ws-feed.exchange.coinbase.com";
    }

    /// <summary>
    /// Subscribes to ticker channel for a product (symbol)
    /// </summary>
    public async Task SubscribeToTicker(string product, CancellationToken cancellationToken = default)
    {
        if (_subscribedProducts.Contains(product))
        {
            _logger.LogWarning("Already subscribed to {Product}", product);
            return;
        }

        var subscribeMessage = new
        {
            type = "subscribe",
            product_ids = new[] { product },
            channels = new[] { "ticker", "matches" }
        };

        var json = JsonSerializer.Serialize(subscribeMessage);
        await SendMessageAsync(json, cancellationToken);

        _subscribedProducts.Add(product);

        _logger.LogInformation("Subscribed to Coinbase ticker for: {Product}", product);
    }

    protected override async Task OnMessageReceivedAsync(string message, CancellationToken cancellationToken)
    {
        try
        {
            using var document = JsonDocument.Parse(message);
            var root = document.RootElement;

            if (!root.TryGetProperty("type", out var typeElement))
            {
                return;
            }

            var messageType = typeElement.GetString();

            switch (messageType)
            {
                case "subscriptions":
                    _logger.LogDebug("Received subscription confirmation from Coinbase");
                    break;
                case "ticker":
                    await HandleTickerMessageAsync(root, cancellationToken);
                    break;
                case "match":
                    await HandleMatchMessageAsync(root, cancellationToken);
                    break;
                case "error":
                    HandleErrorMessage(root);
                    break;
                default:
                    _logger.LogDebug("Unhandled Coinbase message type: {MessageType}", messageType);
                    break;
            }
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error parsing Coinbase WebSocket message: {Message}", message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling Coinbase WebSocket message");
        }
    }

    private async Task HandleTickerMessageAsync(JsonElement root, CancellationToken cancellationToken)
    {
        try
        {
            var productId = root.GetProperty("product_id").GetString();
            var symbol = productId!.Replace("-", ""); // BTC-USD -> BTCUSD

            var price = decimal.Parse(root.GetProperty("price").GetString()!);
            var time = DateTime.Parse(root.GetProperty("time").GetString()!).ToUniversalTime();

            // Coinbase doesn't provide OHLC directly, so we track prices for synthetic candles
            _lastPrices[symbol] = price;

            // For now, we'll emit a simplified candle event with ticker data
            // In production, you'd want to aggregate these into proper candles
            var candleEvent = CandleUpdatedEvent.FromCandle(
                symbol: symbol,
                exchange: "coinbase",
                timeframe: "1m",
                time: time.AddSeconds(-time.Second), // Round to minute
                open: price,
                high: price,
                low: price,
                close: price,
                volume: 0, // Would need to aggregate from trades
                isComplete: false
            );

            await _eventDispatcher.DispatchAsync(candleEvent, cancellationToken);

            _logger.LogDebug("Coinbase ticker: {ProductId} - Price:{Price}", productId, price);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling Coinbase ticker message");
        }
    }

    private async Task HandleMatchMessageAsync(JsonElement root, CancellationToken cancellationToken)
    {
        try
        {
            var productId = root.GetProperty("product_id").GetString();
            var symbol = productId!.Replace("-", ""); // BTC-USD -> BTCUSD

            var tradeId = root.GetProperty("trade_id").GetInt64().ToString();
            var time = DateTime.Parse(root.GetProperty("time").GetString()!).ToUniversalTime();
            var price = decimal.Parse(root.GetProperty("price").GetString()!);
            var size = decimal.Parse(root.GetProperty("size").GetString()!);
            var side = root.GetProperty("side").GetString();
            var isBuyerMaker = side == "sell"; // In Coinbase, "sell" means maker was selling

            // Dispatch trade received event
            var tradeEvent = TradeReceivedEvent.FromTrade(
                symbol: symbol,
                exchange: "coinbase",
                tradeId: tradeId,
                time: time,
                price: price,
                quantity: size,
                isBuyerMaker: isBuyerMaker
            );

            await _eventDispatcher.DispatchAsync(tradeEvent, cancellationToken);

            _logger.LogDebug("Coinbase match: {ProductId} - Price:{Price} Size:{Size} Side:{Side}",
                productId, price, size, side);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling Coinbase match message");
        }
    }

    private void HandleErrorMessage(JsonElement root)
    {
        if (root.TryGetProperty("message", out var messageElement))
        {
            var errorMessage = messageElement.GetString();
            _logger.LogError("Coinbase WebSocket error: {ErrorMessage}", errorMessage);
        }
        else if (root.TryGetProperty("reason", out var reasonElement))
        {
            var reason = reasonElement.GetString();
            _logger.LogError("Coinbase WebSocket error: {Reason}", reason);
        }
    }

    /// <summary>
    /// Subscribes to kline data (ticker channel provides OHLC data via ticker updates)
    /// </summary>
    public Task SubscribeToKlines(string symbol, string interval = "1m", CancellationToken cancellationToken = default)
    {
        // Coinbase doesn't have separate kline streams, we use ticker which provides price updates
        // Convert symbol format: BTCUSD -> BTC-USD
        var product = ConvertSymbolToProduct(symbol);
        return SubscribeToTicker(product, cancellationToken);
    }

    /// <summary>
    /// Subscribes to trade data (matches channel)
    /// </summary>
    public Task SubscribeToTrades(string symbol, CancellationToken cancellationToken = default)
    {
        // Coinbase subscribes to both ticker and matches channels together
        var product = ConvertSymbolToProduct(symbol);
        return SubscribeToTicker(product, cancellationToken);
    }

    /// <summary>
    /// Unsubscribes from kline data for a symbol
    /// </summary>
    public async Task UnsubscribeFromKlines(string symbol, string interval = "1m", CancellationToken cancellationToken = default)
    {
        var product = ConvertSymbolToProduct(symbol);
        await UnsubscribeFromProduct(product, cancellationToken);
    }

    /// <summary>
    /// Unsubscribes from trade data for a symbol
    /// </summary>
    public async Task UnsubscribeFromTrades(string symbol, CancellationToken cancellationToken = default)
    {
        var product = ConvertSymbolToProduct(symbol);
        await UnsubscribeFromProduct(product, cancellationToken);
    }

    /// <summary>
    /// Unsubscribes from a product
    /// </summary>
    private async Task UnsubscribeFromProduct(string product, CancellationToken cancellationToken)
    {
        if (!_subscribedProducts.Contains(product))
        {
            _logger.LogWarning("Not subscribed to {Product}", product);
            return;
        }

        var unsubscribeMessage = new
        {
            type = "unsubscribe",
            product_ids = new[] { product },
            channels = new[] { "ticker", "matches" }
        };

        await SendMessageAsync(JsonSerializer.Serialize(unsubscribeMessage), cancellationToken);
        _subscribedProducts.Remove(product);

        _logger.LogInformation("Unsubscribed from Coinbase: {Product}", product);
    }

    /// <summary>
    /// Disconnects from the WebSocket
    /// </summary>
    public Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        return base.DisconnectAsync();
    }

    /// <summary>
    /// Converts symbol format from BTCUSD to BTC-USD
    /// </summary>
    private string ConvertSymbolToProduct(string symbol)
    {
        // Simple heuristic: if symbol doesn't contain '-', assume it's like BTCUSD and convert to BTC-USD
        if (symbol.Contains("-"))
        {
            return symbol;
        }

        // Common patterns: BTCUSD, ETHUSD, ETHBTC
        if (symbol.EndsWith("USD") && symbol.Length > 3)
        {
            var baseAsset = symbol.Substring(0, symbol.Length - 3);
            return $"{baseAsset}-USD";
        }
        else if (symbol.EndsWith("USDT") && symbol.Length > 4)
        {
            var baseAsset = symbol.Substring(0, symbol.Length - 4);
            return $"{baseAsset}-USD"; // Coinbase uses USD, not USDT
        }
        else if (symbol.EndsWith("BTC") && symbol.Length > 3)
        {
            var baseAsset = symbol.Substring(0, symbol.Length - 3);
            return $"{baseAsset}-BTC";
        }

        return symbol; // Return as-is if we can't determine the format
    }

    protected override Task OnConnectedAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Coinbase WebSocket connected, ready to subscribe to products");
        return Task.CompletedTask;
    }

    protected override Task OnDisconnectedAsync(CancellationToken cancellationToken)
    {
        _logger.LogWarning("Coinbase WebSocket disconnected");
        _subscribedProducts.Clear();
        _lastPrices.Clear();
        return Task.CompletedTask;
    }
}

/// <summary>
/// Configuration options for Coinbase
/// </summary>
public class CoinbaseOptions
{
    public string? WsEndpoint { get; set; }
    public string? RestApiEndpoint { get; set; }
}
