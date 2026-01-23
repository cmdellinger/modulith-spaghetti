using FinChart.Core.Common.Interfaces;

namespace FinChart.Modules.Analytics.Domain.Entities;

/// <summary>
/// Represents a time anchor point for calculating returns
/// Used to track cryptocurrency performance from specific moments in time
/// </summary>
public class AnchorPoint : IEntity<Guid>
{
    public Guid Id { get; private set; }

    /// <summary>
    /// Display name for the anchor point (e.g., "Market Peak 2021", "Pre-Crash")
    /// </summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>
    /// The timestamp of the anchor point
    /// </summary>
    public DateTime AnchorTime { get; private set; }

    /// <summary>
    /// Optional description
    /// </summary>
    public string? Description { get; private set; }

    /// <summary>
    /// When this anchor point was created
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>
    /// When this anchor point was last updated
    /// </summary>
    public DateTime UpdatedAt { get; private set; }

    // EF Core constructor
    private AnchorPoint() { }

    /// <summary>
    /// Creates a new anchor point
    /// </summary>
    public static AnchorPoint Create(
        string name,
        DateTime anchorTime,
        string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty", nameof(name));

        if (anchorTime > DateTime.UtcNow)
            throw new ArgumentException("Anchor time cannot be in the future", nameof(anchorTime));

        return new AnchorPoint
        {
            Id = Guid.NewGuid(),
            Name = name,
            AnchorTime = anchorTime,
            Description = description,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Updates the anchor point details
    /// </summary>
    public void Update(string name, DateTime anchorTime, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty", nameof(name));

        if (anchorTime > DateTime.UtcNow)
            throw new ArgumentException("Anchor time cannot be in the future", nameof(anchorTime));

        Name = name;
        AnchorTime = anchorTime;
        Description = description;
        UpdatedAt = DateTime.UtcNow;
    }
}
