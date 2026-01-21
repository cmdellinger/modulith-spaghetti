namespace FinChart.Modules.MarketData.Application.DTOs;

/// <summary>
/// Data transfer object for trade data
/// </summary>
public sealed record TradeDto
{
    public required long Id { get; init; }
    public required DateTime Time { get; init; }
    public required string Symbol { get; init; }
    public required string Exchange { get; init; }
    public required string TradeId { get; init; }
    public required decimal Price { get; init; }
    public required decimal Quantity { get; init; }
    public bool? IsBuyerMaker { get; init; }
    public required DateTime CreatedAt { get; init; }

    /// <summary>
    /// Creates a TradeDto from a Trade entity
    /// </summary>
    public static TradeDto FromEntity(Domain.Entities.Trade trade)
    {
        return new TradeDto
        {
            Id = trade.Id,
            Time = trade.Time,
            Symbol = trade.Symbol,
            Exchange = trade.Exchange,
            TradeId = trade.TradeId,
            Price = trade.Price,
            Quantity = trade.Quantity,
            IsBuyerMaker = trade.IsBuyerMaker,
            CreatedAt = trade.CreatedAt
        };
    }

    /// <summary>
    /// Creates a collection of TradeDtos from Trade entities
    /// </summary>
    public static IEnumerable<TradeDto> FromEntities(IEnumerable<Domain.Entities.Trade> trades)
    {
        return trades.Select(FromEntity);
    }
}
