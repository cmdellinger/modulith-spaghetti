using FinChart.Modules.MarketData.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinChart.Modules.MarketData.Infrastructure.Persistence;

/// <summary>
/// EF Core configuration for Candle entity
/// </summary>
public class CandleConfiguration : IEntityTypeConfiguration<Candle>
{
    public void Configure(EntityTypeBuilder<Candle> builder)
    {
        // Table name
        builder.ToTable("candles");

        // Primary key
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        // Properties
        builder.Property(c => c.Time)
            .HasColumnName("time")
            .IsRequired();

        builder.Property(c => c.Symbol)
            .HasColumnName("symbol")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(c => c.Exchange)
            .HasColumnName("exchange")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(c => c.Timeframe)
            .HasColumnName("timeframe")
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(c => c.Open)
            .HasColumnName("open")
            .HasPrecision(18, 8)
            .IsRequired();

        builder.Property(c => c.High)
            .HasColumnName("high")
            .HasPrecision(18, 8)
            .IsRequired();

        builder.Property(c => c.Low)
            .HasColumnName("low")
            .HasPrecision(18, 8)
            .IsRequired();

        builder.Property(c => c.Close)
            .HasColumnName("close")
            .HasPrecision(18, 8)
            .IsRequired();

        builder.Property(c => c.Volume)
            .HasColumnName("volume")
            .HasPrecision(18, 8)
            .IsRequired();

        builder.Property(c => c.QuoteVolume)
            .HasColumnName("quote_volume")
            .HasPrecision(18, 8);

        builder.Property(c => c.NumberOfTrades)
            .HasColumnName("number_of_trades");

        builder.Property(c => c.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        // Indexes
        builder.HasIndex(c => new { c.Symbol, c.Exchange, c.Timeframe, c.Time })
            .HasDatabaseName("idx_candles_symbol_exchange_time");

        builder.HasIndex(c => c.Time)
            .HasDatabaseName("idx_candles_time");
    }
}
