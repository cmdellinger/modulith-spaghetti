using System.ComponentModel.DataAnnotations;

namespace FinChart.Modules.MarketData.Application.DTOs;

/// <summary>
/// Query parameters for retrieving trades
/// </summary>
public sealed record GetTradesQuery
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
    /// Maximum number of trades to return (optional)
    /// </summary>
    [Range(1, 10000)]
    public int? Limit { get; init; }
}
