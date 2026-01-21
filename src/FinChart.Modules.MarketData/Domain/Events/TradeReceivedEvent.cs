using FinChart.Core.Common.Interfaces;

namespace FinChart.Modules.MarketData.Domain.Events;

/// <summary>
/// Event raised when a new trade is received from an exchange
/// </summary>
public sealed record TradeReceivedEvent : DomainEvent
{
    public string Symbol { get; init; } = string.Empty;
    public string Exchange { get; init; } = string.Empty;
    public string TradeId { get; init; } = string.Empty;
    public DateTime Time { get; init; }
    public decimal Price { get; init; }
    public decimal Quantity { get; init; }
    public bool? IsBuyerMaker { get; init; }

    public static TradeReceivedEvent FromTrade(
        string symbol,
        string exchange,
        string tradeId,
        DateTime time,
        decimal price,
        decimal quantity,
        bool? isBuyerMaker)
    {
        return new TradeReceivedEvent
        {
            Symbol = symbol,
            Exchange = exchange,
            TradeId = tradeId,
            Time = time,
            Price = price,
            Quantity = quantity,
            IsBuyerMaker = isBuyerMaker
        };
    }
}
