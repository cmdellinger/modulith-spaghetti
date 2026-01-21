namespace FinChart.Core.Common.ValueObjects;

/// <summary>
/// Value object representing a trading symbol (e.g., BTCUSDT, ETHUSDT)
/// </summary>
public sealed record Symbol
{
    public string Value { get; }

    private Symbol(string value)
    {
        Value = value;
    }

    public static Symbol Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Symbol cannot be empty", nameof(value));

        if (value.Length < 3 || value.Length > 20)
            throw new ArgumentException("Symbol must be between 3 and 20 characters", nameof(value));

        return new Symbol(value.ToUpperInvariant());
    }

    public static implicit operator string(Symbol symbol) => symbol.Value;

    public override string ToString() => Value;
}
