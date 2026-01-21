using System.ComponentModel.DataAnnotations;

namespace FinChart.Modules.MarketData.Application.DTOs;

/// <summary>
/// Query parameters for retrieving candles
/// </summary>
public sealed record GetCandlesQuery
{
    /// <summary>
    /// Trading symbol (e.g., "BTCUSDT")
    /// </summary>
    [Required]
    public required string Symbol { get; init; }

    /// <summary>
    /// Exchange name (e.g., "binance", "bybit", "coinbase")
    /// </summary>
    [Required]
    public required string Exchange { get; init; }

    /// <summary>
    /// Timeframe (e.g., "1m", "5m", "15m", "1h", "4h", "1d")
    /// </summary>
    [Required]
    public required string Timeframe { get; init; }

    /// <summary>
    /// Start time for the query (UTC)
    /// </summary>
    [Required]
    public required DateTime From { get; init; }

    /// <summary>
    /// End time for the query (UTC)
    /// </summary>
    [Required]
    public required DateTime To { get; init; }

    /// <summary>
    /// Maximum number of candles to return (optional)
    /// </summary>
    [Range(1, 5000)]
    public int? Limit { get; init; }
}
