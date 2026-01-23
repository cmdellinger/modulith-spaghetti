using FinChart.Modules.OrderBook.Domain.Entities;
using FinChart.Modules.OrderBook.Domain.Repositories;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace FinChart.Modules.OrderBook.Application.Services;

/// <summary>
/// Service for generating order book heatmap data
/// </summary>
public class HeatmapService : IHeatmapService
{
    private readonly IOrderBookRepository _repository;
    private readonly ILogger<HeatmapService> _logger;

    public HeatmapService(
        IOrderBookRepository repository,
        ILogger<HeatmapService> _logger)
    {
        _repository = repository;
        this._logger = _logger;
    }

    public async Task<HeatmapData> GetHeatmapDataAsync(
        string symbol,
        string exchange,
        DateTime from,
        DateTime to,
        int maxSamples = 100,
        int priceLevels = 50,
        CancellationToken cancellationToken = default)
    {
        var snapshots = await _repository.GetSnapshotsForHeatmapAsync(
            symbol, exchange, from, to, maxSamples, cancellationToken);

        var heatmapData = new HeatmapData
        {
            Symbol = symbol,
            Exchange = exchange,
            From = from,
            To = to,
            TimePoints = new List<HeatmapTimePoint>()
        };

        foreach (var snapshot in snapshots)
        {
            var parsedOrderBook = ParseOrderBook(snapshot);

            // Take top N bid and ask levels
            var topBids = parsedOrderBook.Bids
                .OrderByDescending(b => b.Price)
                .Take(priceLevels)
                .ToList();

            var topAsks = parsedOrderBook.Asks
                .OrderBy(a => a.Price)
                .Take(priceLevels)
                .ToList();

            // Calculate cumulative quantities
            var bidLevels = CalculateCumulativeLevels(topBids);
            var askLevels = CalculateCumulativeLevels(topAsks);

            heatmapData.TimePoints.Add(new HeatmapTimePoint
            {
                Time = snapshot.Time,
                BidLevels = bidLevels,
                AskLevels = askLevels
            });
        }

        return heatmapData;
    }

    public async Task<ParsedOrderBook?> GetCurrentOrderBookAsync(
        string symbol,
        string exchange,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await _repository.GetLatestSnapshotAsync(symbol, exchange, cancellationToken);

        if (snapshot == null)
        {
            return null;
        }

        return ParseOrderBook(snapshot);
    }

    private ParsedOrderBook ParseOrderBook(Domain.Entities.OrderBook snapshot)
    {
        var bids = JsonSerializer.Deserialize<List<OrderBookLevel>>(snapshot.Bids) ?? new();
        var asks = JsonSerializer.Deserialize<List<OrderBookLevel>>(snapshot.Asks) ?? new();

        return new ParsedOrderBook
        {
            Time = snapshot.Time,
            Symbol = snapshot.Symbol,
            Exchange = snapshot.Exchange,
            Bids = bids,
            Asks = asks
        };
    }

    private List<HeatmapLevel> CalculateCumulativeLevels(List<OrderBookLevel> levels)
    {
        var heatmapLevels = new List<HeatmapLevel>();
        decimal cumulative = 0;

        foreach (var level in levels)
        {
            cumulative += level.Quantity;
            heatmapLevels.Add(new HeatmapLevel
            {
                Price = level.Price,
                Quantity = level.Quantity,
                CumulativeQuantity = cumulative
            });
        }

        return heatmapLevels;
    }
}
