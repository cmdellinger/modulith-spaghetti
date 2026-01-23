using FinChart.Modules.Analytics.Domain.Entities;
using FinChart.Modules.MarketData.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace FinChart.Modules.Analytics.Application.Services;

/// <summary>
/// Service for generating spaghetti chart data
/// Note: This is a simplified implementation for Phase 6
/// Full persistence with IAnchorPointRepository and ICryptoReturnRepository would be added in production
/// </summary>
public class SpaghettiChartService : ISpaghettiChartService
{
    private readonly IMarketDataRepository _marketDataRepository;
    private readonly IReturnCalculationService _returnCalculationService;
    private readonly ILogger<SpaghettiChartService> _logger;

    // In-memory storage for demo purposes (would use repositories in production)
    private static readonly List<AnchorPoint> _anchorPoints = new();

    public SpaghettiChartService(
        IMarketDataRepository marketDataRepository,
        IReturnCalculationService returnCalculationService,
        ILogger<SpaghettiChartService> logger)
    {
        _marketDataRepository = marketDataRepository;
        _returnCalculationService = returnCalculationService;
        _logger = logger;
    }

    public async Task<SpaghettiChartData> GetSpaghettiChartDataAsync(
        Guid anchorPointId,
        int topN = 200,
        CancellationToken cancellationToken = default)
    {
        var anchorPoint = _anchorPoints.FirstOrDefault(ap => ap.Id == anchorPointId);
        if (anchorPoint == null)
        {
            throw new InvalidOperationException($"Anchor point {anchorPointId} not found");
        }

        // Get all available symbols
        var symbols = await _marketDataRepository.GetSymbolsAsync(cancellationToken);
        var symbolList = symbols.Take(topN).ToList();

        _logger.LogInformation(
            "Generating spaghetti chart for {Count} symbols from anchor point {Name}",
            symbolList.Count, anchorPoint.Name);

        var lines = new List<CryptoReturnLine>();

        // Calculate returns for each symbol
        // For simplicity, using coinbase exchange for all
        const string exchange = "coinbase";

        foreach (var symbol in symbolList)
        {
            try
            {
                var currentReturn = await _returnCalculationService.CalculateReturnForSymbolAsync(
                    symbol, exchange, anchorPoint.AnchorTime, cancellationToken);

                if (currentReturn.HasValue)
                {
                    // For now, just include the current return as a single data point
                    // Full implementation would query historical returns from crypto_returns table
                    lines.Add(new CryptoReturnLine
                    {
                        Symbol = symbol,
                        Exchange = exchange,
                        CurrentReturn = currentReturn.Value,
                        DataPoints = new List<ReturnDataPoint>
                        {
                            new ReturnDataPoint
                            {
                                Time = DateTime.UtcNow,
                                ReturnPercent = currentReturn.Value
                            }
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to calculate return for {Symbol}", symbol);
            }
        }

        return new SpaghettiChartData
        {
            AnchorPointId = anchorPoint.Id,
            AnchorPointName = anchorPoint.Name,
            AnchorTime = anchorPoint.AnchorTime,
            Lines = lines.OrderByDescending(l => l.CurrentReturn).ToList()
        };
    }

    public Task<IEnumerable<AnchorPoint>> GetAnchorPointsAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_anchorPoints.OrderByDescending(ap => ap.AnchorTime).AsEnumerable());
    }

    public Task<AnchorPoint> CreateAnchorPointAsync(
        string name,
        DateTime anchorTime,
        string? description = null,
        CancellationToken cancellationToken = default)
    {
        var anchorPoint = AnchorPoint.Create(name, anchorTime, description);
        _anchorPoints.Add(anchorPoint);

        _logger.LogInformation("Created anchor point {Name} at {Time}", name, anchorTime);

        return Task.FromResult(anchorPoint);
    }

    public Task<AnchorPoint> UpdateAnchorPointAsync(
        Guid id,
        string name,
        DateTime anchorTime,
        string? description = null,
        CancellationToken cancellationToken = default)
    {
        var anchorPoint = _anchorPoints.FirstOrDefault(ap => ap.Id == id);
        if (anchorPoint == null)
        {
            throw new InvalidOperationException($"Anchor point {id} not found");
        }

        anchorPoint.Update(name, anchorTime, description);

        _logger.LogInformation("Updated anchor point {Id} to {Name} at {Time}", id, name, anchorTime);

        return Task.FromResult(anchorPoint);
    }

    public Task DeleteAnchorPointAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var anchorPoint = _anchorPoints.FirstOrDefault(ap => ap.Id == id);
        if (anchorPoint != null)
        {
            _anchorPoints.Remove(anchorPoint);
            _logger.LogInformation("Deleted anchor point {Id}", id);
        }

        return Task.CompletedTask;
    }
}
