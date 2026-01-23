using FinChart.Core.Common.Interfaces;

namespace FinChart.Modules.Analytics.Domain.Entities;

/// <summary>
/// Represents a cryptocurrency's return percentage from an anchor point at a specific time
/// </summary>
public class CryptoReturn : IEntity<long>
{
    public long Id { get; private set; }

    /// <summary>
    /// Timestamp of this return calculation
    /// </summary>
    public DateTime Time { get; private set; }

    /// <summary>
    /// Trading symbol (e.g., BTCUSDT)
    /// </summary>
    public string Symbol { get; private set; } = string.Empty;

    /// <summary>
    /// Exchange name (e.g., binance, coinbase)
    /// </summary>
    public string Exchange { get; private set; } = string.Empty;

    /// <summary>
    /// Reference to the anchor point
    /// </summary>
    public Guid AnchorPointId { get; private set; }

    /// <summary>
    /// Return percentage from the anchor point
    /// Positive values indicate gains, negative indicate losses
    /// </summary>
    public decimal ReturnPercent { get; private set; }

    /// <summary>
    /// Current price at this timestamp
    /// </summary>
    public decimal CurrentPrice { get; private set; }

    /// <summary>
    /// Price at the anchor point
    /// </summary>
    public decimal AnchorPrice { get; private set; }

    /// <summary>
    /// When this record was created
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    // EF Core constructor
    private CryptoReturn() { }

    /// <summary>
    /// Creates a new crypto return record
    /// </summary>
    public static CryptoReturn Create(
        DateTime time,
        string symbol,
        string exchange,
        Guid anchorPointId,
        decimal currentPrice,
        decimal anchorPrice)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            throw new ArgumentException("Symbol cannot be empty", nameof(symbol));

        if (string.IsNullOrWhiteSpace(exchange))
            throw new ArgumentException("Exchange cannot be empty", nameof(exchange));

        if (anchorPrice <= 0)
            throw new ArgumentException("Anchor price must be positive", nameof(anchorPrice));

        if (currentPrice < 0)
            throw new ArgumentException("Current price cannot be negative", nameof(currentPrice));

        var returnPercent = ((currentPrice - anchorPrice) / anchorPrice) * 100;

        return new CryptoReturn
        {
            Time = time,
            Symbol = symbol.ToUpperInvariant(),
            Exchange = exchange.ToLowerInvariant(),
            AnchorPointId = anchorPointId,
            CurrentPrice = currentPrice,
            AnchorPrice = anchorPrice,
            ReturnPercent = returnPercent,
            CreatedAt = DateTime.UtcNow
        };
    }
}
