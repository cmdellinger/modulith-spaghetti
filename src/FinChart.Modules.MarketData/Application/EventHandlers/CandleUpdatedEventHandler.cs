using FinChart.Core.Events;
using FinChart.Modules.MarketData.Domain.Entities;
using FinChart.Modules.MarketData.Domain.Events;
using FinChart.Modules.MarketData.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.MarketData.Application.EventHandlers;

/// <summary>
/// Handles CandleUpdatedEvent by persisting candle data to the database
/// </summary>
public class CandleUpdatedEventHandler : IDomainEventHandler<CandleUpdatedEvent>
{
    private readonly IMarketDataRepository _repository;
    private readonly ILogger<CandleUpdatedEventHandler> _logger;

    public CandleUpdatedEventHandler(
        IMarketDataRepository repository,
        ILogger<CandleUpdatedEventHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task HandleAsync(CandleUpdatedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            // Get or create the candle for this time bucket
            var candle = await _repository.GetOrCreateCandleAsync(
                domainEvent.Symbol,
                domainEvent.Exchange,
                domainEvent.Timeframe,
                domainEvent.Time,
                cancellationToken
            );

            // Update candle with new data
            // For the first update (when all values are 0), set all OHLCV values including open
            if (candle.Open == 0 && candle.High == 0 && candle.Low == 0 && candle.Close == 0)
            {
                // First update - set open price using reflection
                var openProperty = typeof(Candle).GetProperty(nameof(Candle.Open));
                openProperty?.SetValue(candle, domainEvent.Open);

                candle.Update(
                    high: domainEvent.High,
                    low: domainEvent.Low,
                    close: domainEvent.Close,
                    volume: domainEvent.Volume
                );
            }
            else
            {
                // Subsequent updates - only update high, low, close, volume (open stays the same)
                candle.Update(
                    high: domainEvent.High,
                    low: domainEvent.Low,
                    close: domainEvent.Close,
                    volume: domainEvent.Volume
                );
            }

            // Save changes
            await _repository.UpdateAsync(candle, cancellationToken);

            _logger.LogDebug(
                "Persisted candle: {Symbol} {Exchange} {Timeframe} at {Time} - OHLC: {Open}/{High}/{Low}/{Close} Complete: {IsComplete}",
                domainEvent.Symbol,
                domainEvent.Exchange,
                domainEvent.Timeframe,
                domainEvent.Time,
                domainEvent.Open,
                domainEvent.High,
                domainEvent.Low,
                domainEvent.Close,
                domainEvent.IsComplete
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error persisting candle: {Symbol} {Exchange} {Timeframe} at {Time}",
                domainEvent.Symbol,
                domainEvent.Exchange,
                domainEvent.Timeframe,
                domainEvent.Time
            );
            throw;
        }
    }
}
