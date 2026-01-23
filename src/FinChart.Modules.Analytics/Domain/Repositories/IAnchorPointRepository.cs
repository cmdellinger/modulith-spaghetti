using FinChart.Core.Common.Interfaces;
using FinChart.Modules.Analytics.Domain.Entities;

namespace FinChart.Modules.Analytics.Domain.Repositories;

/// <summary>
/// Repository interface for anchor point entities
/// </summary>
public interface IAnchorPointRepository : IRepository<AnchorPoint, Guid>
{
    /// <summary>
    /// Gets all anchor points ordered by anchor time descending
    /// </summary>
    Task<IEnumerable<AnchorPoint>> GetAllOrderedAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an anchor point by name
    /// </summary>
    Task<AnchorPoint?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
}
