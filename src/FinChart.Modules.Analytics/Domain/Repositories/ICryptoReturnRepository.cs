using FinChart.Core.Common.Interfaces;
using FinChart.Modules.Analytics.Domain.Entities;

namespace FinChart.Modules.Analytics.Domain.Repositories;

/// <summary>
/// Repository interface for crypto return entities
/// </summary>
public interface ICryptoReturnRepository : IRepository<CryptoReturn, long>
{
    /// <summary>
    /// Gets returns for a specific anchor point and time range
    /// </summary>
    Task<IEnumerable<CryptoReturn>> GetReturnsByAnchorAsync(
        Guid anchorPointId,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets returns for a specific symbol and anchor point
    /// </summary>
    Task<IEnumerable<CryptoReturn>> GetReturnsBySymbolAsync(
        string symbol,
        Guid anchorPointId,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the latest returns for all symbols from a specific anchor point
    /// </summary>
    Task<IEnumerable<CryptoReturn>> GetLatestReturnsAsync(
        Guid anchorPointId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a batch of crypto returns
    /// </summary>
    Task AddBatchAsync(IEnumerable<CryptoReturn> returns, CancellationToken cancellationToken = default);
}
