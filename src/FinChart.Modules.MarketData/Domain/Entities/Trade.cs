using FinChart.Core.Common.Interfaces;

namespace FinChart.Modules.MarketData.Domain.Entities;

/// <summary>
/// Represents an individual trade execution
/// </summary>
public class Trade : IEntity<long>
{
    public long Id { get; private set; }

    /// <summary>
    /// Timestamp when the trade occurred
    /// </summary>
    public DateTime Time { get; private set; }

    /// <summary>
    /// Trading symbol (e.g., BTCUSDT)
    /// </summary>
    public string Symbol { get; private set; } = string.Empty;

    /// <summary>
    /// Exchange name (e.g., binance, bybit)
    /// </summary>
    public string Exchange { get; private set; } = string.Empty;

    /// <summary>
    /// Exchange-specific trade identifier
    /// </summary>
    public string TradeId { get; private set; } = string.Empty;

    /// <summary>
    /// Trade price
    /// </summary>
    public decimal Price { get; private set; }

    /// <summary>
    /// Trade quantity in base currency
    /// </summary>
    public decimal Quantity { get; private set; }

    /// <summary>
    /// True if the buyer was the maker (sell side)
    /// </summary>
    public bool? IsBuyerMaker { get; private set; }

    /// <summary>
    /// When this record was created
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    // EF Core constructor
    private Trade() { }

    /// <summary>
    /// Creates a new trade
    /// </summary>
    public static Trade Create(
        DateTime time,
        string symbol,
        string exchange,
        string tradeId,
        decimal price,
        decimal quantity,
        bool? isBuyerMaker = null)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            throw new ArgumentException("Symbol cannot be empty", nameof(symbol));

        if (string.IsNullOrWhiteSpace(exchange))
            throw new ArgumentException("Exchange cannot be empty", nameof(exchange));

        if (string.IsNullOrWhiteSpace(tradeId))
            throw new ArgumentException("TradeId cannot be empty", nameof(tradeId));

        if (price <= 0)
            throw new ArgumentException("Price must be positive", nameof(price));

        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        return new Trade
        {
            Time = time,
            Symbol = symbol.ToUpperInvariant(),
            Exchange = exchange.ToLowerInvariant(),
            TradeId = tradeId,
            Price = price,
            Quantity = quantity,
            IsBuyerMaker = isBuyerMaker,
            CreatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Gets the total value of the trade (price * quantity)
    /// </summary>
    public decimal GetValue() => Price * Quantity;

    /// <summary>
    /// Gets the trade side (buy or sell)
    /// </summary>
    public string GetSide()
    {
        if (!IsBuyerMaker.HasValue)
            return "unknown";

        return IsBuyerMaker.Value ? "sell" : "buy";
    }
}
