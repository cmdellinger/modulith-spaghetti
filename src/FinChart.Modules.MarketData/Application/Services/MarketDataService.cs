using FinChart.Modules.MarketData.Application.DTOs;
using FinChart.Modules.MarketData.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.MarketData.Application.Services;

/// <summary>
/// Service implementation for market data operations
/// </summary>
public class MarketDataService : IMarketDataService
{
    private readonly IMarketDataRepository _repository;
    private readonly ILogger<MarketDataService> _logger;

    public MarketDataService(
        IMarketDataRepository repository,
        ILogger<MarketDataService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<IEnumerable<CandleDto>> GetCandlesAsync(
        string symbol,
        string exchange,
        string timeframe,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug(
            "Getting candles for {Symbol} {Exchange} {Timeframe} from {From} to {To}",
            symbol, exchange, timeframe, from, to);

        var candles = await _repository.GetCandlesAsync(
            symbol, exchange, timeframe, from, to, cancellationToken);

        var dtos = CandleDto.FromEntities(candles);

        _logger.LogDebug("Retrieved {Count} candles", dtos.Count());

        return dtos;
    }

    public async Task<CandleDto?> GetLatestCandleAsync(
        string symbol,
        string exchange,
        string timeframe,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug(
            "Getting latest candle for {Symbol} {Exchange} {Timeframe}",
            symbol, exchange, timeframe);

        var candle = await _repository.GetLatestCandleAsync(
            symbol, exchange, timeframe, cancellationToken);

        if (candle == null)
        {
            _logger.LogDebug("No candle found");
            return null;
        }

        return CandleDto.FromEntity(candle);
    }

    public async Task<IEnumerable<TradeDto>> GetTradesAsync(
        string symbol,
        string exchange,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug(
            "Getting trades for {Symbol} {Exchange} from {From} to {To}",
            symbol, exchange, from, to);

        var trades = await _repository.GetTradesAsync(
            symbol, exchange, from, to, cancellationToken);

        var dtos = TradeDto.FromEntities(trades);

        _logger.LogDebug("Retrieved {Count} trades", dtos.Count());

        return dtos;
    }

    public async Task<IEnumerable<string>> GetSymbolsAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting all symbols");

        var symbols = await _repository.GetSymbolsAsync(cancellationToken);

        _logger.LogDebug("Retrieved {Count} symbols", symbols.Count());

        return symbols;
    }

    public async Task<IEnumerable<string>> GetSymbolsByExchangeAsync(
        string exchange,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting symbols for exchange {Exchange}", exchange);

        var symbols = await _repository.GetSymbolsByExchangeAsync(exchange, cancellationToken);

        _logger.LogDebug("Retrieved {Count} symbols for {Exchange}", symbols.Count(), exchange);

        return symbols;
    }
}
