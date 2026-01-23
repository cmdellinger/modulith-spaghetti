using FinChart.Modules.MarketData.Infrastructure.Persistence;
using FinChart.Modules.OrderBook.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.OrderBook.Infrastructure.Persistence;

/// <summary>
/// Repository implementation for order book entities
/// </summary>
public class OrderBookRepository : IOrderBookRepository
{
    private readonly MarketDataDbContext _context;
    private readonly ILogger<OrderBookRepository> _logger;

    public OrderBookRepository(
        MarketDataDbContext context,
        ILogger<OrderBookRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Domain.Entities.OrderBook?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.Set<Domain.Entities.OrderBook>()
            .FirstOrDefaultAsync(ob => ob.Id == id, cancellationToken);
    }

    public async Task<Domain.Entities.OrderBook?> GetLatestSnapshotAsync(
        string symbol,
        string exchange,
        CancellationToken cancellationToken = default)
    {
        return await _context.Set<Domain.Entities.OrderBook>()
            .Where(ob => ob.Symbol == symbol.ToUpper() && ob.Exchange == exchange.ToLower())
            .OrderByDescending(ob => ob.Time)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IEnumerable<Domain.Entities.OrderBook>> GetSnapshotsAsync(
        string symbol,
        string exchange,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        return await _context.Set<Domain.Entities.OrderBook>()
            .Where(ob =>
                ob.Symbol == symbol.ToUpper() &&
                ob.Exchange == exchange.ToLower() &&
                ob.Time >= from &&
                ob.Time <= to)
            .OrderBy(ob => ob.Time)
            .ToListAsync(cancellationToken);
    }

    public async Task<Domain.Entities.OrderBook> AddSnapshotAsync(
        Domain.Entities.OrderBook orderBook,
        CancellationToken cancellationToken = default)
    {
        _context.Set<Domain.Entities.OrderBook>().Add(orderBook);
        await _context.SaveChangesAsync(cancellationToken);
        return orderBook;
    }

    public async Task<IEnumerable<Domain.Entities.OrderBook>> GetSnapshotsForHeatmapAsync(
        string symbol,
        string exchange,
        DateTime from,
        DateTime to,
        int maxSamples = 100,
        CancellationToken cancellationToken = default)
    {
        var timeRange = to - from;
        var sampleInterval = timeRange.TotalSeconds / maxSamples;

        // Use TimescaleDB's time_bucket function for efficient sampling
        var rawSql = $@"
            SELECT DISTINCT ON (time_bucket('{sampleInterval} seconds', time))
                id, time, symbol, exchange, bids, asks, created_at
            FROM orderbook.order_book_snapshots
            WHERE symbol = {{0}}
              AND exchange = {{1}}
              AND time >= {{2}}
              AND time <= {{3}}
            ORDER BY time_bucket('{sampleInterval} seconds', time), time DESC";

        return await _context.Set<Domain.Entities.OrderBook>()
            .FromSqlRaw(rawSql, symbol.ToUpper(), exchange.ToLower(), from, to)
            .ToListAsync(cancellationToken);
    }

    public async Task<Domain.Entities.OrderBook> AddAsync(Domain.Entities.OrderBook entity, CancellationToken cancellationToken = default)
    {
        return await AddSnapshotAsync(entity, cancellationToken);
    }

    public async Task UpdateAsync(Domain.Entities.OrderBook entity, CancellationToken cancellationToken = default)
    {
        _context.Set<Domain.Entities.OrderBook>().Update(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        var entity = await GetByIdAsync(id, cancellationToken);
        if (entity != null)
        {
            _context.Set<Domain.Entities.OrderBook>().Remove(entity);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task DeleteAsync(Domain.Entities.OrderBook entity, CancellationToken cancellationToken = default)
    {
        _context.Set<Domain.Entities.OrderBook>().Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IEnumerable<Domain.Entities.OrderBook>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Set<Domain.Entities.OrderBook>()
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Domain.Entities.OrderBook>> FindAsync(
        System.Linq.Expressions.Expression<Func<Domain.Entities.OrderBook, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return await _context.Set<Domain.Entities.OrderBook>()
            .Where(predicate)
            .ToListAsync(cancellationToken);
    }

    public async Task AddRangeAsync(IEnumerable<Domain.Entities.OrderBook> entities, CancellationToken cancellationToken = default)
    {
        _context.Set<Domain.Entities.OrderBook>().AddRange(entities);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> AnyAsync(
        System.Linq.Expressions.Expression<Func<Domain.Entities.OrderBook, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return await _context.Set<Domain.Entities.OrderBook>()
            .AnyAsync(predicate, cancellationToken);
    }

    public async Task<int> CountAsync(
        System.Linq.Expressions.Expression<Func<Domain.Entities.OrderBook, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return await _context.Set<Domain.Entities.OrderBook>()
            .CountAsync(predicate, cancellationToken);
    }
}
