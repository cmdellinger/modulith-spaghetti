using FinChart.Core.Events;
using FinChart.Modules.MarketData.Domain.Entities;
using FinChart.Modules.MarketData.Domain.Events;
using FinChart.Modules.MarketData.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.MarketData.Application.EventHandlers;

/// <summary>
/// Handles TradeReceivedEvent by persisting trade data to the database
/// </summary>
public class TradeReceivedEventHandler : IDomainEventHandler<TradeReceivedEvent>
{
    private readonly IMarketDataRepository _repository;
    private readonly ILogger<TradeReceivedEventHandler> _logger;

    public TradeReceivedEventHandler(
        IMarketDataRepository repository,
        ILogger<TradeReceivedEventHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task HandleAsync(TradeReceivedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            // Create trade entity from event
            var trade = Trade.Create(
                time: domainEvent.Time,
                symbol: domainEvent.Symbol,
                exchange: domainEvent.Exchange,
                tradeId: domainEvent.TradeId,
                price: domainEvent.Price,
                quantity: domainEvent.Quantity,
                isBuyerMaker: domainEvent.IsBuyerMaker
            );

            // Persist to database
            await _repository.AddTradeAsync(trade, cancellationToken);

            _logger.LogDebug(
                "Persisted trade: {Symbol} {Exchange} {TradeId} at {Time} - Price: {Price}, Quantity: {Quantity}",
                domainEvent.Symbol,
                domainEvent.Exchange,
                domainEvent.TradeId,
                domainEvent.Time,
                domainEvent.Price,
                domainEvent.Quantity
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error persisting trade: {Symbol} {Exchange} {TradeId} at {Time}",
                domainEvent.Symbol,
                domainEvent.Exchange,
                domainEvent.TradeId,
                domainEvent.Time
            );
            throw;
        }
    }
}
