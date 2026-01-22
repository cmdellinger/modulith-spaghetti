namespace FinChart.Modules.Caching.Services;

/// <summary>
/// Interface for managing Redis streams
/// </summary>
public interface IRedisStreamManager
{
    /// <summary>
    /// Adds a message to a Redis stream
    /// </summary>
    Task<string> AddToStreamAsync(string streamKey, IDictionary<string, string> fields, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads messages from a Redis stream
    /// </summary>
    Task<IEnumerable<StreamMessage>> ReadStreamAsync(string streamKey, string? startId = null, int count = 100, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads messages from multiple streams
    /// </summary>
    Task<IDictionary<string, IEnumerable<StreamMessage>>> ReadStreamsAsync(IEnumerable<string> streamKeys, string? startId = null, int count = 100, CancellationToken cancellationToken = default);

    /// <summary>
    /// Trims a stream to a maximum length
    /// </summary>
    Task TrimStreamAsync(string streamKey, int maxLength, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the length of a stream
    /// </summary>
    Task<long> GetStreamLengthAsync(string streamKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a stream
    /// </summary>
    Task DeleteStreamAsync(string streamKey, CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents a message in a Redis stream
/// </summary>
public record StreamMessage
{
    public required string Id { get; init; }
    public required IDictionary<string, string> Fields { get; init; }
}
