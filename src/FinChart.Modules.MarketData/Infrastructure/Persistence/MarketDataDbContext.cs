using FinChart.Modules.MarketData.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinChart.Modules.MarketData.Infrastructure.Persistence;

/// <summary>
/// DbContext for market data (candles, trades)
/// </summary>
public class MarketDataDbContext : DbContext
{
    public MarketDataDbContext(DbContextOptions<MarketDataDbContext> options)
        : base(options)
    {
    }

    public DbSet<Candle> Candles => Set<Candle>();
    public DbSet<Trade> Trades => Set<Trade>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply configurations
        modelBuilder.ApplyConfiguration(new CandleConfiguration());
        modelBuilder.ApplyConfiguration(new TradeConfiguration());

        // Set default schema
        modelBuilder.HasDefaultSchema("market_data");
    }
}
