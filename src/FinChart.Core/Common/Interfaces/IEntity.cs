namespace FinChart.Core.Common.Interfaces;

/// <summary>
/// Base interface for all entities in the system
/// </summary>
public interface IEntity
{
    /// <summary>
    /// Unique identifier for the entity
    /// </summary>
    object GetId();
}

/// <summary>
/// Generic base interface for entities with typed ID
/// </summary>
/// <typeparam name="TId">Type of the entity identifier</typeparam>
public interface IEntity<TId> : IEntity where TId : notnull
{
    /// <summary>
    /// Unique identifier for the entity
    /// </summary>
    TId Id { get; }

    object IEntity.GetId() => Id;
}
