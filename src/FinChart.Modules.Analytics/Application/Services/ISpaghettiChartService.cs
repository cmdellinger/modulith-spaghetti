using FinChart.Modules.Analytics.Domain.Entities;

namespace FinChart.Modules.Analytics.Application.Services;

/// <summary>
/// Service for generating spaghetti chart data showing returns of multiple cryptocurrencies
/// </summary>
public interface ISpaghettiChartService
{
    /// <summary>
    /// Gets spaghetti chart data for the top N symbols from an anchor point
    /// </summary>
    Task<SpaghettiChartData> GetSpaghettiChartDataAsync(
        Guid anchorPointId,
        int topN = 200,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all anchor points
    /// </summary>
    Task<IEnumerable<AnchorPoint>> GetAnchorPointsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new anchor point
    /// </summary>
    Task<AnchorPoint> CreateAnchorPointAsync(
        string name,
        DateTime anchorTime,
        string? description = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing anchor point
    /// </summary>
    Task<AnchorPoint> UpdateAnchorPointAsync(
        Guid id,
        string name,
        DateTime anchorTime,
        string? description = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes an anchor point
    /// </summary>
    Task DeleteAnchorPointAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents spaghetti chart data
/// </summary>
public record SpaghettiChartData
{
    public Guid AnchorPointId { get; init; }
    public string AnchorPointName { get; init; } = string.Empty;
    public DateTime AnchorTime { get; init; }
    public List<CryptoReturnLine> Lines { get; init; } = new();
}

/// <summary>
/// Represents a single cryptocurrency's return line in the spaghetti chart
/// </summary>
public record CryptoReturnLine
{
    public string Symbol { get; init; } = string.Empty;
    public string Exchange { get; init; } = string.Empty;
    public decimal CurrentReturn { get; init; }
    public List<ReturnDataPoint> DataPoints { get; init; } = new();
}

/// <summary>
/// Represents a single data point in the return line
/// </summary>
public record ReturnDataPoint
{
    public DateTime Time { get; init; }
    public decimal ReturnPercent { get; init; }
}
