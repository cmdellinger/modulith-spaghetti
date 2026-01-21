using FinChart.Modules.MarketData.Domain.Entities;
using FinChart.Modules.MarketData.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq.Expressions;

namespace FinChart.Modules.MarketData.Infrastructure.Persistence;

/// <summary>
/// Repository implementation for market data
/// </summary>
public class MarketDataRepository : IMarketDataRepository
{
    private readonly MarketDataDbContext _context;
    private readonly ILogger<MarketDataRepository> _logger;

    public MarketDataRepository(
        MarketDataDbContext context,
        ILogger<MarketDataRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    #region IRepository<Candle, long> Implementation

    public async Task<Candle?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.Candles.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task<IEnumerable<Candle>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Candles.ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Candle>> FindAsync(
        Expression<Func<Candle, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return await _context.Candles.Where(predicate).ToListAsync(cancellationToken);
    }

    public async Task<Candle> AddAsync(Candle entity, CancellationToken cancellationToken = default)
    {
        var entry = await _context.Candles.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return entry.Entity;
    }

    public async Task AddRangeAsync(IEnumerable<Candle> entities, CancellationToken cancellationToken = default)
    {
        await _context.Candles.AddRangeAsync(entities, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Candle entity, CancellationToken cancellationToken = default)
    {
        _context.Candles.Update(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Candle entity, CancellationToken cancellationToken = default)
    {
        _context.Candles.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        var entity = await GetByIdAsync(id, cancellationToken);
        if (entity != null)
        {
            await DeleteAsync(entity, cancellationToken);
        }
    }

    public async Task<bool> AnyAsync(
        Expression<Func<Candle, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return await _context.Candles.AnyAsync(predicate, cancellationToken);
    }

    public async Task<int> CountAsync(
        Expression<Func<Candle, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return await _context.Candles.CountAsync(predicate, cancellationToken);
    }

    #endregion

    #region Market Data Specific Methods

    public async Task<IEnumerable<Candle>> GetCandlesAsync(
        string symbol,
        string exchange,
        string timeframe,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        return await _context.Candles
            .Where(c => c.Symbol == symbol.ToUpperInvariant()
                     && c.Exchange == exchange.ToLowerInvariant()
                     && c.Timeframe == timeframe.ToLowerInvariant()
                     && c.Time >= from
                     && c.Time <= to)
            .OrderBy(c => c.Time)
            .ToListAsync(cancellationToken);
    }

    public async Task<Candle?> GetLatestCandleAsync(
        string symbol,
        string exchange,
        string timeframe,
        CancellationToken cancellationToken = default)
    {
        return await _context.Candles
            .Where(c => c.Symbol == symbol.ToUpperInvariant()
                     && c.Exchange == exchange.ToLowerInvariant()
                     && c.Timeframe == timeframe.ToLowerInvariant())
            .OrderByDescending(c => c.Time)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Candle> GetOrCreateCandleAsync(
        string symbol,
        string exchange,
        string timeframe,
        DateTime time,
        CancellationToken cancellationToken = default)
    {
        // Round time to the start of the period
        var roundedTime = RoundTimeToTimeframe(time, timeframe);

        // Try to find existing candle
        var existingCandle = await _context.Candles
            .Where(c => c.Symbol == symbol.ToUpperInvariant()
                     && c.Exchange == exchange.ToLowerInvariant()
                     && c.Timeframe == timeframe.ToLowerInvariant()
                     && c.Time == roundedTime)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingCandle != null)
        {
            return existingCandle;
        }

        // Create new candle with placeholder values (will be updated immediately after)
        // We use 0 for all values - the caller should update with actual values right after
        var newCandle = Candle.Create(
            time: roundedTime,
            symbol: symbol,
            exchange: exchange,
            timeframe: timeframe,
            open: 0,
            high: 0,
            low: 0,
            close: 0,
            volume: 0
        );

        var entry = await _context.Candles.AddAsync(newCandle, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogDebug("Created new candle: {Symbol} {Exchange} {Timeframe} at {Time}",
            symbol, exchange, timeframe, roundedTime);

        return entry.Entity;
    }

    public async Task<Trade> AddTradeAsync(Trade trade, CancellationToken cancellationToken = default)
    {
        var entry = await _context.Trades.AddAsync(trade, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return entry.Entity;
    }

    public async Task<IEnumerable<Trade>> GetTradesAsync(
        string symbol,
        string exchange,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        return await _context.Trades
            .Where(t => t.Symbol == symbol.ToUpperInvariant()
                     && t.Exchange == exchange.ToLowerInvariant()
                     && t.Time >= from
                     && t.Time <= to)
            .OrderBy(t => t.Time)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<string>> GetSymbolsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Candles
            .Select(c => c.Symbol)
            .Distinct()
            .OrderBy(s => s)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<string>> GetSymbolsByExchangeAsync(
        string exchange,
        CancellationToken cancellationToken = default)
    {
        return await _context.Candles
            .Where(c => c.Exchange == exchange.ToLowerInvariant())
            .Select(c => c.Symbol)
            .Distinct()
            .OrderBy(s => s)
            .ToListAsync(cancellationToken);
    }

    #endregion

    #region Helper Methods

    private DateTime RoundTimeToTimeframe(DateTime time, string timeframe)
    {
        return timeframe.ToLowerInvariant() switch
        {
            "1m" => new DateTime(time.Year, time.Month, time.Day, time.Hour, time.Minute, 0, DateTimeKind.Utc),
            "3m" => new DateTime(time.Year, time.Month, time.Day, time.Hour, (time.Minute / 3) * 3, 0, DateTimeKind.Utc),
            "5m" => new DateTime(time.Year, time.Month, time.Day, time.Hour, (time.Minute / 5) * 5, 0, DateTimeKind.Utc),
            "15m" => new DateTime(time.Year, time.Month, time.Day, time.Hour, (time.Minute / 15) * 15, 0, DateTimeKind.Utc),
            "30m" => new DateTime(time.Year, time.Month, time.Day, time.Hour, (time.Minute / 30) * 30, 0, DateTimeKind.Utc),
            "1h" => new DateTime(time.Year, time.Month, time.Day, time.Hour, 0, 0, DateTimeKind.Utc),
            "2h" => new DateTime(time.Year, time.Month, time.Day, (time.Hour / 2) * 2, 0, 0, DateTimeKind.Utc),
            "4h" => new DateTime(time.Year, time.Month, time.Day, (time.Hour / 4) * 4, 0, 0, DateTimeKind.Utc),
            "6h" => new DateTime(time.Year, time.Month, time.Day, (time.Hour / 6) * 6, 0, 0, DateTimeKind.Utc),
            "8h" => new DateTime(time.Year, time.Month, time.Day, (time.Hour / 8) * 8, 0, 0, DateTimeKind.Utc),
            "12h" => new DateTime(time.Year, time.Month, time.Day, (time.Hour / 12) * 12, 0, 0, DateTimeKind.Utc),
            "1d" => new DateTime(time.Year, time.Month, time.Day, 0, 0, 0, DateTimeKind.Utc),
            _ => time
        };
    }

    #endregion
}
