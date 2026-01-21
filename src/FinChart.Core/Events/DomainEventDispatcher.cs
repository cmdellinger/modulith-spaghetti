using FinChart.Core.Common.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FinChart.Core.Events;

/// <summary>
/// In-process domain event dispatcher for the modulith architecture
/// </summary>
public class DomainEventDispatcher : IDomainEventDispatcher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DomainEventDispatcher> _logger;

    public DomainEventDispatcher(
        IServiceProvider serviceProvider,
        ILogger<DomainEventDispatcher> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    /// <summary>
    /// Dispatches a domain event to all registered handlers
    /// </summary>
    public async Task DispatchAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
        where TEvent : IDomainEvent
    {
        _logger.LogInformation(
            "Dispatching domain event {EventType} with ID {EventId}",
            typeof(TEvent).Name,
            domainEvent.EventId);

        using var scope = _serviceProvider.CreateScope();
        var handlers = scope.ServiceProvider.GetServices<IDomainEventHandler<TEvent>>();

        var tasks = handlers.Select(handler => HandleEventSafelyAsync(handler, domainEvent, cancellationToken));
        await Task.WhenAll(tasks);

        _logger.LogInformation(
            "Completed dispatching domain event {EventType} to {HandlerCount} handler(s)",
            typeof(TEvent).Name,
            handlers.Count());
    }

    /// <summary>
    /// Dispatches multiple domain events in sequence
    /// </summary>
    public async Task DispatchManyAsync(
        IEnumerable<IDomainEvent> domainEvents,
        CancellationToken cancellationToken = default)
    {
        foreach (var domainEvent in domainEvents)
        {
            await DispatchAsync((dynamic)domainEvent, cancellationToken);
        }
    }

    private async Task HandleEventSafelyAsync<TEvent>(
        IDomainEventHandler<TEvent> handler,
        TEvent domainEvent,
        CancellationToken cancellationToken) where TEvent : IDomainEvent
    {
        try
        {
            await handler.HandleAsync(domainEvent, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error handling domain event {EventType} with handler {HandlerType}",
                typeof(TEvent).Name,
                handler.GetType().Name);

            // Don't rethrow - we want other handlers to continue processing
        }
    }
}

/// <summary>
/// Interface for domain event dispatcher
/// </summary>
public interface IDomainEventDispatcher
{
    Task DispatchAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
        where TEvent : IDomainEvent;

    Task DispatchManyAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default);
}
