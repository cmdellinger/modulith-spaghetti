using FinChart.Modules.MarketData.Application.Services;

namespace FinChart.Api.BackgroundServices;

/// <summary>
/// Background service that manages the market data collector lifecycle
/// </summary>
public class MarketDataCollectorBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<MarketDataCollectorBackgroundService> _logger;
    private readonly IConfiguration _configuration;

    public MarketDataCollectorBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<MarketDataCollectorBackgroundService> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Market Data Collector Background Service starting");

        try
        {
            // Wait a bit for the application to fully start
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

            using var scope = _serviceProvider.CreateScope();
            var collectorService = scope.ServiceProvider.GetRequiredService<IMarketDataCollectorService>();

            // Start the collector (connects to all exchanges)
            await collectorService.StartAsync(stoppingToken);

            // Subscribe to default symbols from configuration
            await SubscribeToDefaultSymbolsAsync(collectorService, stoppingToken);

            _logger.LogInformation("Market Data Collector Background Service started successfully");

            // Keep running until cancellation is requested
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Market Data Collector Background Service is stopping");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in Market Data Collector Background Service");
            throw;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Market Data Collector Background Service stopping");

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var collectorService = scope.ServiceProvider.GetRequiredService<IMarketDataCollectorService>();
            await collectorService.StopAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error stopping Market Data Collector");
        }

        await base.StopAsync(cancellationToken);
        _logger.LogInformation("Market Data Collector Background Service stopped");
    }

    private async Task SubscribeToDefaultSymbolsAsync(
        IMarketDataCollectorService collectorService,
        CancellationToken cancellationToken)
    {
        try
        {
            // Get default symbols from configuration
            var defaultSymbols = _configuration.GetSection("MarketData:DefaultSymbols").Get<DefaultSymbolConfig[]>();

            if (defaultSymbols == null || !defaultSymbols.Any())
            {
                _logger.LogWarning("No default symbols configured");
                return;
            }

            _logger.LogInformation("Subscribing to {Count} default symbols", defaultSymbols.Length);

            foreach (var symbolConfig in defaultSymbols)
            {
                try
                {
                    // Subscribe to klines
                    if (symbolConfig.SubscribeKlines)
                    {
                        await collectorService.SubscribeToKlinesAsync(
                            symbolConfig.Exchange,
                            symbolConfig.Symbol,
                            symbolConfig.Interval ?? "1m",
                            cancellationToken);

                        _logger.LogInformation(
                            "Subscribed to klines: {Exchange} {Symbol} {Interval}",
                            symbolConfig.Exchange,
                            symbolConfig.Symbol,
                            symbolConfig.Interval ?? "1m");
                    }

                    // Subscribe to trades
                    if (symbolConfig.SubscribeTrades)
                    {
                        await collectorService.SubscribeToTradesAsync(
                            symbolConfig.Exchange,
                            symbolConfig.Symbol,
                            cancellationToken);

                        _logger.LogInformation(
                            "Subscribed to trades: {Exchange} {Symbol}",
                            symbolConfig.Exchange,
                            symbolConfig.Symbol);
                    }

                    // Small delay between subscriptions to avoid overwhelming the exchanges
                    await Task.Delay(100, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "Error subscribing to {Exchange} {Symbol}",
                        symbolConfig.Exchange,
                        symbolConfig.Symbol);
                }
            }

            _logger.LogInformation("Finished subscribing to default symbols");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error subscribing to default symbols");
        }
    }

    private class DefaultSymbolConfig
    {
        public string Exchange { get; set; } = string.Empty;
        public string Symbol { get; set; } = string.Empty;
        public string? Interval { get; set; }
        public bool SubscribeKlines { get; set; } = true;
        public bool SubscribeTrades { get; set; } = true;
    }
}
