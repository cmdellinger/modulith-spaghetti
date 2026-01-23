namespace FinChart.Modules.Analytics.Application.Services;

/// <summary>
/// Service for calculating cryptocurrency returns from anchor points
/// </summary>
public interface IReturnCalculationService
{
    /// <summary>
    /// Calculates return percentage between two prices
    /// </summary>
    decimal CalculateReturn(decimal anchorPrice, decimal currentPrice);

    /// <summary>
    /// Calculates returns for a symbol from an anchor point to current time
    /// </summary>
    Task<decimal?> CalculateReturnForSymbolAsync(
        string symbol,
        string exchange,
        DateTime anchorTime,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Calculates returns for multiple symbols from an anchor point
    /// </summary>
    Task<Dictionary<string, decimal>> CalculateReturnsForSymbolsAsync(
        IEnumerable<string> symbols,
        string exchange,
        DateTime anchorTime,
        CancellationToken cancellationToken = default);
}
