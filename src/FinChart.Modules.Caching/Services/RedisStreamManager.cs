using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace FinChart.Modules.Caching.Services;

/// <summary>
/// Redis stream manager implementation
/// </summary>
public class RedisStreamManager : IRedisStreamManager
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisStreamManager> _logger;

    public RedisStreamManager(
        IConnectionMultiplexer redis,
        ILogger<RedisStreamManager> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    private IDatabase Database => _redis.GetDatabase();

    public async Task<string> AddToStreamAsync(
        string streamKey,
        IDictionary<string, string> fields,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var entries = fields.Select(kvp => new NameValueEntry(kvp.Key, kvp.Value)).ToArray();
            var messageId = await Database.StreamAddAsync(streamKey, entries);
            return messageId.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding message to stream: {StreamKey}", streamKey);
            throw;
        }
    }

    public async Task<IEnumerable<StreamMessage>> ReadStreamAsync(
        string streamKey,
        string? startId = null,
        int count = 100,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var id = string.IsNullOrEmpty(startId) ? "0-0" : startId;
            var entries = await Database.StreamReadAsync(streamKey, id, count);

            return entries.Select(e => new StreamMessage
            {
                Id = e.Id.ToString(),
                Fields = e.Values.ToDictionary(v => v.Name.ToString(), v => v.Value.ToString())
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading stream: {StreamKey}", streamKey);
            return Enumerable.Empty<StreamMessage>();
        }
    }

    public async Task<IDictionary<string, IEnumerable<StreamMessage>>> ReadStreamsAsync(
        IEnumerable<string> streamKeys,
        string? startId = null,
        int count = 100,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var id = string.IsNullOrEmpty(startId) ? "0-0" : startId;
            var positions = streamKeys.Select(k => new StreamPosition(k, id)).ToArray();
            var results = await Database.StreamReadAsync(positions, count);

            var dictionary = new Dictionary<string, IEnumerable<StreamMessage>>();

            foreach (var result in results)
            {
                var messages = result.Entries.Select(e => new StreamMessage
                {
                    Id = e.Id.ToString(),
                    Fields = e.Values.ToDictionary(v => v.Name.ToString(), v => v.Value.ToString())
                }).ToList();

                dictionary[result.Key.ToString()] = messages;
            }

            return dictionary;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading multiple streams");
            return new Dictionary<string, IEnumerable<StreamMessage>>();
        }
    }

    public async Task TrimStreamAsync(
        string streamKey,
        int maxLength,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await Database.StreamTrimAsync(streamKey, maxLength, useApproximateMaxLength: true);
            _logger.LogDebug("Trimmed stream {StreamKey} to max length {MaxLength}", streamKey, maxLength);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error trimming stream: {StreamKey}", streamKey);
        }
    }

    public async Task<long> GetStreamLengthAsync(
        string streamKey,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await Database.StreamLengthAsync(streamKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting stream length: {StreamKey}", streamKey);
            return 0;
        }
    }

    public async Task DeleteStreamAsync(
        string streamKey,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await Database.KeyDeleteAsync(streamKey);
            _logger.LogInformation("Deleted stream: {StreamKey}", streamKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting stream: {StreamKey}", streamKey);
        }
    }
}
