using FinChart.Modules.MarketData.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinChart.Modules.MarketData.Infrastructure.Persistence;

/// <summary>
/// EF Core configuration for Trade entity
/// </summary>
public class TradeConfiguration : IEntityTypeConfiguration<Trade>
{
    public void Configure(EntityTypeBuilder<Trade> builder)
    {
        // Table name
        builder.ToTable("trades");

        // Primary key
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        // Properties
        builder.Property(t => t.Time)
            .HasColumnName("time")
            .IsRequired();

        builder.Property(t => t.Symbol)
            .HasColumnName("symbol")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(t => t.Exchange)
            .HasColumnName("exchange")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(t => t.TradeId)
            .HasColumnName("trade_id")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(t => t.Price)
            .HasColumnName("price")
            .HasPrecision(18, 8)
            .IsRequired();

        builder.Property(t => t.Quantity)
            .HasColumnName("quantity")
            .HasPrecision(18, 8)
            .IsRequired();

        builder.Property(t => t.IsBuyerMaker)
            .HasColumnName("is_buyer_maker");

        builder.Property(t => t.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        // Indexes
        builder.HasIndex(t => new { t.Symbol, t.Exchange, t.Time })
            .HasDatabaseName("idx_trades_symbol_exchange_time");

        builder.HasIndex(t => new { t.Exchange, t.TradeId })
            .HasDatabaseName("idx_trades_trade_id");
    }
}
