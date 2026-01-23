using FinChart.Core.Common.Interfaces;

namespace FinChart.Modules.OrderBook.Domain.Entities;

/// <summary>
/// Represents an order book snapshot with bids and asks
/// </summary>
public class OrderBook : IEntity<long>
{
    public long Id { get; private set; }

    /// <summary>
    /// Snapshot timestamp
    /// </summary>
    public DateTime Time { get; private set; }

    /// <summary>
    /// Trading symbol (e.g., BTCUSDT)
    /// </summary>
    public string Symbol { get; private set; } = string.Empty;

    /// <summary>
    /// Exchange name (e.g., binance, bybit, coinbase)
    /// </summary>
    public string Exchange { get; private set; } = string.Empty;

    /// <summary>
    /// Bid levels (buy orders) as JSON
    /// Format: [{"price": 50000.0, "quantity": 1.5}, ...]
    /// </summary>
    public string Bids { get; private set; } = string.Empty;

    /// <summary>
    /// Ask levels (sell orders) as JSON
    /// Format: [{"price": 50100.0, "quantity": 2.0}, ...]
    /// </summary>
    public string Asks { get; private set; } = string.Empty;

    /// <summary>
    /// When this record was created
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    // EF Core constructor
    private OrderBook() { }

    /// <summary>
    /// Creates a new order book snapshot
    /// </summary>
    public static OrderBook Create(
        DateTime time,
        string symbol,
        string exchange,
        string bids,
        string asks)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            throw new ArgumentException("Symbol cannot be empty", nameof(symbol));

        if (string.IsNullOrWhiteSpace(exchange))
            throw new ArgumentException("Exchange cannot be empty", nameof(exchange));

        if (string.IsNullOrWhiteSpace(bids))
            throw new ArgumentException("Bids cannot be empty", nameof(bids));

        if (string.IsNullOrWhiteSpace(asks))
            throw new ArgumentException("Asks cannot be empty", nameof(asks));

        return new OrderBook
        {
            Time = time,
            Symbol = symbol.ToUpperInvariant(),
            Exchange = exchange.ToLowerInvariant(),
            Bids = bids,
            Asks = asks,
            CreatedAt = DateTime.UtcNow
        };
    }
}

/// <summary>
/// Represents a single price level in the order book
/// </summary>
public record OrderBookLevel(decimal Price, decimal Quantity);

/// <summary>
/// Represents parsed order book data
/// </summary>
public class ParsedOrderBook
{
    public DateTime Time { get; init; }
    public string Symbol { get; init; } = string.Empty;
    public string Exchange { get; init; } = string.Empty;
    public List<OrderBookLevel> Bids { get; init; } = new();
    public List<OrderBookLevel> Asks { get; init; } = new();

    /// <summary>
    /// Gets the best bid (highest buy price)
    /// </summary>
    public decimal? BestBid => Bids.OrderByDescending(b => b.Price).FirstOrDefault()?.Price;

    /// <summary>
    /// Gets the best ask (lowest sell price)
    /// </summary>
    public decimal? BestAsk => Asks.OrderBy(a => a.Price).FirstOrDefault()?.Price;

    /// <summary>
    /// Gets the spread between best bid and ask
    /// </summary>
    public decimal? Spread => BestAsk.HasValue && BestBid.HasValue ? BestAsk.Value - BestBid.Value : null;

    /// <summary>
    /// Gets the mid price
    /// </summary>
    public decimal? MidPrice => BestAsk.HasValue && BestBid.HasValue ? (BestAsk.Value + BestBid.Value) / 2 : null;
}
