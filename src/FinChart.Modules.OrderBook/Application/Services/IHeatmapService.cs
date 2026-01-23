using FinChart.Modules.OrderBook.Domain.Entities;

namespace FinChart.Modules.OrderBook.Application.Services;

/// <summary>
/// Service for generating order book heatmap data
/// </summary>
public interface IHeatmapService
{
    /// <summary>
    /// Gets heatmap data for visualization
    /// Returns time-series data of order book depth at different price levels
    /// </summary>
    Task<HeatmapData> GetHeatmapDataAsync(
        string symbol,
        string exchange,
        DateTime from,
        DateTime to,
        int maxSamples = 100,
        int priceLevels = 50,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the current order book with parsed levels
    /// </summary>
    Task<ParsedOrderBook?> GetCurrentOrderBookAsync(
        string symbol,
        string exchange,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents heatmap data for visualization
/// </summary>
public record HeatmapData
{
    public string Symbol { get; init; } = string.Empty;
    public string Exchange { get; init; } = string.Empty;
    public DateTime From { get; init; }
    public DateTime To { get; init; }
    public List<HeatmapTimePoint> TimePoints { get; init; } = new();
}

/// <summary>
/// Represents a single time point in the heatmap
/// </summary>
public record HeatmapTimePoint
{
    public DateTime Time { get; init; }
    public List<HeatmapLevel> BidLevels { get; init; } = new();
    public List<HeatmapLevel> AskLevels { get; init; } = new();
}

/// <summary>
/// Represents a price level in the heatmap
/// </summary>
public record HeatmapLevel
{
    public decimal Price { get; init; }
    public decimal Quantity { get; init; }
    public decimal CumulativeQuantity { get; init; }
}
