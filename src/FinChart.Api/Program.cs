using FinChart.Api.BackgroundServices;
using FinChart.Core.Events;
using FinChart.Modules.Caching.Services;
using FinChart.Modules.Charts.Application.Services;
using FinChart.Modules.Charts.Domain.Services;
using FinChart.Modules.MarketData.Application.EventHandlers;
using FinChart.Modules.MarketData.Application.Services;
using FinChart.Modules.MarketData.Domain.Events;
using FinChart.Modules.MarketData.Domain.Repositories;
using FinChart.Modules.MarketData.Infrastructure.Connectors;
using FinChart.Modules.MarketData.Infrastructure.Persistence;
using FinChart.Modules.Notifications.EventHandlers;
using FinChart.Modules.Notifications.Hubs;
using FinChart.Modules.Notifications.Services;
using FinChart.Modules.OrderBook.Application.Services;
using FinChart.Modules.OrderBook.Domain.Repositories;
using FinChart.Modules.OrderBook.Infrastructure.Persistence;
using FinChart.Modules.Analytics.Application.Services;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// Configure Controllers
builder.Services.AddControllers();

// Configure Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "FinChart API",
        Version = "v1",
        Description = "Financial charting application API for real-time market data"
    });
});

// Configure Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<MarketDataDbContext>(options =>
    options.UseNpgsql(connectionString, npgsqlOptions =>
    {
        npgsqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorCodesToAdd: null);
    }));

// Configure Redis
var redisConnectionString = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var configuration = ConfigurationOptions.Parse(redisConnectionString);
    configuration.AbortOnConnectFail = false;
    return ConnectionMultiplexer.Connect(configuration);
});

// Configure SignalR
builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
    options.MaximumReceiveMessageSize = 102400; // 100KB
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
});

// Configure Core Services
builder.Services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();

// Configure MarketData Module Services
builder.Services.AddScoped<IMarketDataRepository, MarketDataRepository>();
builder.Services.AddScoped<IMarketDataService, MarketDataService>();
builder.Services.AddSingleton<IMarketDataCollectorService, MarketDataCollectorService>();

// Configure Exchange Connectors
builder.Services.Configure<BinanceOptions>(builder.Configuration.GetSection("Exchanges:Binance"));
builder.Services.Configure<BybitOptions>(builder.Configuration.GetSection("Exchanges:Bybit"));
builder.Services.Configure<CoinbaseOptions>(builder.Configuration.GetSection("Exchanges:Coinbase"));
builder.Services.AddSingleton<BinanceConnector>();
builder.Services.AddSingleton<BybitConnector>();
builder.Services.AddSingleton<CoinbaseConnector>();

// Configure Caching Services
builder.Services.AddSingleton<ICacheService, CacheService>();
builder.Services.AddSingleton<IRedisStreamManager, RedisStreamManager>();
builder.Services.AddSingleton<MarketDataCacheService>();

// Configure Charts Module Services
builder.Services.AddSingleton<CandleAggregationService>();
builder.Services.AddScoped<IChartDataService, ChartDataService>();

// Configure OrderBook Module Services
builder.Services.AddScoped<IOrderBookRepository, OrderBookRepository>();
builder.Services.AddScoped<IHeatmapService, HeatmapService>();

// Configure Analytics Module Services
builder.Services.AddScoped<IReturnCalculationService, ReturnCalculationService>();
builder.Services.AddScoped<ISpaghettiChartService, SpaghettiChartService>();

// Configure Notification Services
builder.Services.AddScoped<IMarketDataNotificationService, MarketDataNotificationService>();
builder.Services.AddScoped<IChartNotificationService, ChartNotificationService>();
builder.Services.AddScoped<IOrderBookNotificationService, OrderBookNotificationService>();

// Configure Event Handlers - Persistence
builder.Services.AddScoped<IDomainEventHandler<CandleUpdatedEvent>, CandleUpdatedEventHandler>();
builder.Services.AddScoped<IDomainEventHandler<TradeReceivedEvent>, TradeReceivedEventHandler>();

// Configure Event Handlers - Notifications (run in parallel with persistence)
builder.Services.AddScoped<IDomainEventHandler<CandleUpdatedEvent>, CandleUpdatedNotificationHandler>();
builder.Services.AddScoped<IDomainEventHandler<TradeReceivedEvent>, TradeReceivedNotificationHandler>();

// Configure Background Services
builder.Services.AddHostedService<MarketDataCollectorBackgroundService>();

// Configure CORS for Angular frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp", policy =>
    {
        policy.WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? new[] { "http://localhost:4200" })
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

var app = builder.Build();

// Run database migrations
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<MarketDataDbContext>();
        await context.Database.MigrateAsync();
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while migrating the database");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "FinChart API v1");
    });
}

app.UseHttpsRedirection();

app.UseCors("AllowAngularApp");

app.UseAuthorization();

app.MapControllers();

// Map SignalR hubs
app.MapHub<MarketDataHub>("/hubs/marketdata");
app.MapHub<ChartHub>("/hubs/charts");
app.MapHub<OrderBookHub>("/hubs/orderbook");

// Health check endpoint for Docker
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

app.Run();
