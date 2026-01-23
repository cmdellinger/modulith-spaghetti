using FinChart.Core.Common.Interfaces;
using FinChart.Modules.OrderBook.Domain.Entities;

namespace FinChart.Modules.OrderBook.Domain.Repositories;

/// <summary>
/// Repository interface for order book entities
/// </summary>
public interface IOrderBookRepository : IRepository<Entities.OrderBook, long>
{
    /// <summary>
    /// Gets the latest order book snapshot for a symbol and exchange
    /// </summary>
    Task<Entities.OrderBook?> GetLatestSnapshotAsync(
        string symbol,
        string exchange,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets order book snapshots for a symbol and exchange within a time range
    /// </summary>
    Task<IEnumerable<Entities.OrderBook>> GetSnapshotsAsync(
        string symbol,
        string exchange,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an order book snapshot
    /// </summary>
    Task<Entities.OrderBook> AddSnapshotAsync(
        Entities.OrderBook orderBook,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets order book snapshots for heatmap generation
    /// Samples snapshots at regular intervals to reduce data volume
    /// </summary>
    Task<IEnumerable<Entities.OrderBook>> GetSnapshotsForHeatmapAsync(
        string symbol,
        string exchange,
        DateTime from,
        DateTime to,
        int maxSamples = 100,
        CancellationToken cancellationToken = default);
}
