using FinChart.Modules.MarketData.Infrastructure.Connectors;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.MarketData.Application.Services;

/// <summary>
/// Service implementation for managing market data collection from exchanges
/// </summary>
public class MarketDataCollectorService : IMarketDataCollectorService
{
    private readonly Dictionary<string, IExchangeConnector> _connectors;
    private readonly ILogger<MarketDataCollectorService> _logger;
    private bool _isRunning;

    public MarketDataCollectorService(
        BinanceConnector binanceConnector,
        BybitConnector bybitConnector,
        CoinbaseConnector coinbaseConnector,
        ILogger<MarketDataCollectorService> logger)
    {
        _logger = logger;
        _connectors = new Dictionary<string, IExchangeConnector>(StringComparer.OrdinalIgnoreCase)
        {
            { "binance", binanceConnector },
            { "bybit", bybitConnector },
            { "coinbase", coinbaseConnector }
        };
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_isRunning)
        {
            _logger.LogWarning("Market data collector is already running");
            return;
        }

        _logger.LogInformation("Starting market data collector for {Count} exchanges", _connectors.Count);

        var tasks = _connectors.Select(kvp => StartConnectorAsync(kvp.Key, kvp.Value, cancellationToken));
        await Task.WhenAll(tasks);

        _isRunning = true;
        _logger.LogInformation("Market data collector started successfully");
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (!_isRunning)
        {
            _logger.LogWarning("Market data collector is not running");
            return;
        }

        _logger.LogInformation("Stopping market data collector");

        var tasks = _connectors.Select(kvp => StopConnectorAsync(kvp.Key, kvp.Value, cancellationToken));
        await Task.WhenAll(tasks);

        _isRunning = false;
        _logger.LogInformation("Market data collector stopped successfully");
    }

    public async Task SubscribeToKlinesAsync(
        string exchange,
        string symbol,
        string interval = "1m",
        CancellationToken cancellationToken = default)
    {
        var connector = GetConnector(exchange);

        _logger.LogInformation(
            "Subscribing to klines: {Exchange} {Symbol} {Interval}",
            exchange, symbol, interval);

        await connector.SubscribeToKlines(symbol, interval, cancellationToken);
    }

    public async Task SubscribeToTradesAsync(
        string exchange,
        string symbol,
        CancellationToken cancellationToken = default)
    {
        var connector = GetConnector(exchange);

        _logger.LogInformation(
            "Subscribing to trades: {Exchange} {Symbol}",
            exchange, symbol);

        await connector.SubscribeToTrades(symbol, cancellationToken);
    }

    public async Task UnsubscribeFromKlinesAsync(
        string exchange,
        string symbol,
        string interval = "1m",
        CancellationToken cancellationToken = default)
    {
        var connector = GetConnector(exchange);

        _logger.LogInformation(
            "Unsubscribing from klines: {Exchange} {Symbol} {Interval}",
            exchange, symbol, interval);

        await connector.UnsubscribeFromKlines(symbol, interval, cancellationToken);
    }

    public async Task UnsubscribeFromTradesAsync(
        string exchange,
        string symbol,
        CancellationToken cancellationToken = default)
    {
        var connector = GetConnector(exchange);

        _logger.LogInformation(
            "Unsubscribing from trades: {Exchange} {Symbol}",
            exchange, symbol);

        await connector.UnsubscribeFromTrades(symbol, cancellationToken);
    }

    public bool IsConnected(string exchange)
    {
        if (!_connectors.TryGetValue(exchange, out var connector))
        {
            return false;
        }

        return connector.IsConnected;
    }

    private async Task StartConnectorAsync(
        string exchangeName,
        IExchangeConnector connector,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Starting connector for {Exchange}", exchangeName);
            await connector.ConnectAsync(cancellationToken);
            _logger.LogInformation("Connector for {Exchange} started successfully", exchangeName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start connector for {Exchange}", exchangeName);
            throw;
        }
    }

    private async Task StopConnectorAsync(
        string exchangeName,
        IExchangeConnector connector,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Stopping connector for {Exchange}", exchangeName);
            await connector.DisconnectAsync(cancellationToken);
            _logger.LogInformation("Connector for {Exchange} stopped successfully", exchangeName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to stop connector for {Exchange}", exchangeName);
            // Don't throw on disconnect failures
        }
    }

    private IExchangeConnector GetConnector(string exchange)
    {
        if (!_connectors.TryGetValue(exchange, out var connector))
        {
            throw new ArgumentException($"Unknown exchange: {exchange}", nameof(exchange));
        }

        return connector;
    }
}
