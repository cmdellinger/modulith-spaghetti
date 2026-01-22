using Microsoft.Extensions.Logging;

namespace FinChart.Modules.Caching.Services;

/// <summary>
/// Specialized caching service for market data with predefined key patterns
/// </summary>
public class MarketDataCacheService
{
    private readonly ICacheService _cacheService;
    private readonly ILogger<MarketDataCacheService> _logger;

    // Cache key patterns
    private const string CandleKeyPattern = "candles:{0}:{1}:{2}"; // exchange:symbol:timeframe
    private const string LatestCandleKeyPattern = "candles:latest:{0}:{1}:{2}"; // exchange:symbol:timeframe
    private const string TradeKeyPattern = "trades:{0}:{1}"; // exchange:symbol
    private const string SymbolsKeyPattern = "symbols:{0}"; // exchange
    private const string PriceKeyPattern = "price:latest:{0}:{1}"; // exchange:symbol

    private static readonly TimeSpan DefaultCandleExpiration = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan LatestCandleExpiration = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan TradeExpiration = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan PriceExpiration = TimeSpan.FromSeconds(10);

    public MarketDataCacheService(
        ICacheService cacheService,
        ILogger<MarketDataCacheService> logger)
    {
        _cacheService = cacheService;
        _logger = logger;
    }

    #region Candle Caching

    /// <summary>
    /// Gets candles from cache
    /// </summary>
    public async Task<T?> GetCandlesAsync<T>(
        string exchange,
        string symbol,
        string timeframe,
        CancellationToken cancellationToken = default)
    {
        var key = string.Format(CandleKeyPattern, exchange.ToLowerInvariant(), symbol.ToUpperInvariant(), timeframe.ToLowerInvariant());
        return await _cacheService.GetAsync<T>(key, cancellationToken);
    }

    /// <summary>
    /// Sets candles in cache
    /// </summary>
    public async Task SetCandlesAsync<T>(
        string exchange,
        string symbol,
        string timeframe,
        T candles,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        var key = string.Format(CandleKeyPattern, exchange.ToLowerInvariant(), symbol.ToUpperInvariant(), timeframe.ToLowerInvariant());
        await _cacheService.SetAsync(key, candles, expiration ?? DefaultCandleExpiration, cancellationToken);
    }

    /// <summary>
    /// Gets the latest candle from cache
    /// </summary>
    public async Task<T?> GetLatestCandleAsync<T>(
        string exchange,
        string symbol,
        string timeframe,
        CancellationToken cancellationToken = default)
    {
        var key = string.Format(LatestCandleKeyPattern, exchange.ToLowerInvariant(), symbol.ToUpperInvariant(), timeframe.ToLowerInvariant());
        return await _cacheService.GetAsync<T>(key, cancellationToken);
    }

    /// <summary>
    /// Sets the latest candle in cache
    /// </summary>
    public async Task SetLatestCandleAsync<T>(
        string exchange,
        string symbol,
        string timeframe,
        T candle,
        CancellationToken cancellationToken = default)
    {
        var key = string.Format(LatestCandleKeyPattern, exchange.ToLowerInvariant(), symbol.ToUpperInvariant(), timeframe.ToLowerInvariant());
        await _cacheService.SetAsync(key, candle, LatestCandleExpiration, cancellationToken);
    }

    /// <summary>
    /// Removes candles from cache
    /// </summary>
    public async Task RemoveCandlesAsync(
        string exchange,
        string symbol,
        string timeframe,
        CancellationToken cancellationToken = default)
    {
        var key = string.Format(CandleKeyPattern, exchange.ToLowerInvariant(), symbol.ToUpperInvariant(), timeframe.ToLowerInvariant());
        await _cacheService.RemoveAsync(key, cancellationToken);
    }

    #endregion

    #region Trade Caching

    /// <summary>
    /// Gets recent trades from cache
    /// </summary>
    public async Task<T?> GetTradesAsync<T>(
        string exchange,
        string symbol,
        CancellationToken cancellationToken = default)
    {
        var key = string.Format(TradeKeyPattern, exchange.ToLowerInvariant(), symbol.ToUpperInvariant());
        return await _cacheService.GetAsync<T>(key, cancellationToken);
    }

    /// <summary>
    /// Sets recent trades in cache
    /// </summary>
    public async Task SetTradesAsync<T>(
        string exchange,
        string symbol,
        T trades,
        CancellationToken cancellationToken = default)
    {
        var key = string.Format(TradeKeyPattern, exchange.ToLowerInvariant(), symbol.ToUpperInvariant());
        await _cacheService.SetAsync(key, trades, TradeExpiration, cancellationToken);
    }

    #endregion

    #region Price Caching

    /// <summary>
    /// Gets the latest price from cache
    /// </summary>
    public async Task<decimal?> GetLatestPriceAsync(
        string exchange,
        string symbol,
        CancellationToken cancellationToken = default)
    {
        var key = string.Format(PriceKeyPattern, exchange.ToLowerInvariant(), symbol.ToUpperInvariant());
        return await _cacheService.GetAsync<decimal?>(key, cancellationToken);
    }

    /// <summary>
    /// Sets the latest price in cache
    /// </summary>
    public async Task SetLatestPriceAsync(
        string exchange,
        string symbol,
        decimal price,
        CancellationToken cancellationToken = default)
    {
        var key = string.Format(PriceKeyPattern, exchange.ToLowerInvariant(), symbol.ToUpperInvariant());
        await _cacheService.SetAsync(key, price, PriceExpiration, cancellationToken);
    }

    #endregion

    #region Symbol Caching

    /// <summary>
    /// Gets symbols from cache
    /// </summary>
    public async Task<T?> GetSymbolsAsync<T>(
        string exchange,
        CancellationToken cancellationToken = default)
    {
        var key = string.Format(SymbolsKeyPattern, exchange.ToLowerInvariant());
        return await _cacheService.GetAsync<T>(key, cancellationToken);
    }

    /// <summary>
    /// Sets symbols in cache
    /// </summary>
    public async Task SetSymbolsAsync<T>(
        string exchange,
        T symbols,
        CancellationToken cancellationToken = default)
    {
        var key = string.Format(SymbolsKeyPattern, exchange.ToLowerInvariant());
        await _cacheService.SetAsync(key, symbols, TimeSpan.FromHours(1), cancellationToken);
    }

    #endregion

    #region Cache Invalidation

    /// <summary>
    /// Invalidates all caches for a specific symbol
    /// </summary>
    public async Task InvalidateSymbolAsync(
        string exchange,
        string symbol,
        CancellationToken cancellationToken = default)
    {
        var pattern = $"*:{exchange.ToLowerInvariant()}:{symbol.ToUpperInvariant()}:*";
        var keys = await _cacheService.GetKeysAsync(pattern, cancellationToken);
        await _cacheService.RemoveManyAsync(keys, cancellationToken);

        _logger.LogInformation("Invalidated cache for {Exchange} {Symbol}", exchange, symbol);
    }

    /// <summary>
    /// Invalidates all caches for an exchange
    /// </summary>
    public async Task InvalidateExchangeAsync(
        string exchange,
        CancellationToken cancellationToken = default)
    {
        var pattern = $"*:{exchange.ToLowerInvariant()}:*";
        var keys = await _cacheService.GetKeysAsync(pattern, cancellationToken);
        await _cacheService.RemoveManyAsync(keys, cancellationToken);

        _logger.LogInformation("Invalidated cache for exchange {Exchange}", exchange);
    }

    #endregion
}
