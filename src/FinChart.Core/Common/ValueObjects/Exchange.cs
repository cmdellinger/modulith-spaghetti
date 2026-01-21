namespace FinChart.Core.Common.ValueObjects;

/// <summary>
/// Value object representing a cryptocurrency exchange
/// </summary>
public sealed record Exchange
{
    public string Value { get; }

    private Exchange(string value)
    {
        Value = value;
    }

    public static Exchange Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Exchange cannot be empty", nameof(value));

        if (value.Length < 3 || value.Length > 20)
            throw new ArgumentException("Exchange must be between 3 and 20 characters", nameof(value));

        return new Exchange(value.ToLowerInvariant());
    }

    // Predefined exchanges
    public static Exchange Binance => Create("binance");
    public static Exchange Bybit => Create("bybit");
    public static Exchange Coinbase => Create("coinbase");
    public static Exchange Kraken => Create("kraken");

    public static implicit operator string(Exchange exchange) => exchange.Value;

    public override string ToString() => Value;
}
