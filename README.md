# FinChart - Financial Charting Modulith Application

A TradingView-style financial charting application built as a .NET modulith with Angular frontend. Provides real-time cryptocurrency price charts, order book heatmaps, and spaghetti charts for portfolio analysis.

## Features

- **Real-Time Candlestick Charts**: Live price data with multiple timeframes (1m, 5m, 15m, 1h, 4h, 1d)
- **Order Book Heatmaps**: Historical and current depth visualization (Market Monkey Terminal style)
- **Spaghetti Charts**: Track returns of top 200 cryptocurrencies with custom anchor points
- **Multi-Exchange Support**: Binance, Bybit, and Coinbase integration
- **Time-Series Storage**: TimescaleDB for efficient historical data storage
- **Real-Time Caching**: Redis for hot data and stream aggregation
- **WebSocket Streams**: Live data from multiple exchanges
- **SignalR Integration**: Real-time frontend updates

## Architecture

### Modulith Structure

The application uses a modulith architecture - a modular monolith that can be deployed as a single unit but maintains clear module boundaries for future microservices migration if needed.

**Modules:**
1. **FinChart.Core** - Shared kernel (interfaces, value objects, domain events)
2. **FinChart.Modules.MarketData** - Exchange connectors, candle aggregation
3. **FinChart.Modules.OrderBook** - Order book state management, heatmap generation
4. **FinChart.Modules.Charts** - Chart data preparation, timeframe conversion
5. **FinChart.Modules.Analytics** - Return calculations, spaghetti chart logic
6. **FinChart.Modules.Caching** - Redis stream management
7. **FinChart.Modules.Persistence** - EF Core, TimescaleDB configuration
8. **FinChart.Modules.Notifications** - SignalR hubs for real-time updates
9. **FinChart.Api** - Web API controllers, background services

### Technology Stack

**Backend:**
- .NET 7 (ASP.NET Core Web API)
- Entity Framework Core 7.0
- Npgsql (PostgreSQL/TimescaleDB driver)
- StackExchange.Redis
- SignalR

**Frontend:**
- Angular 17/18
- Highcharts (charting library)
- @microsoft/signalr (real-time communication)
- Angular CDK (drag/drop, resize)

**Infrastructure:**
- TimescaleDB (PostgreSQL 16 + TimescaleDB extension)
- Redis 7
- Docker & Docker Compose
- Nginx (frontend serving)

## Project Structure

```
modulith-spaghetti/
├── src/
│   ├── FinChart.Core/                    # Shared kernel
│   │   ├── Common/
│   │   │   ├── Interfaces/               # IEntity, IRepository, IDomainEvent
│   │   │   ├── ValueObjects/             # Symbol, Exchange, TimeFrame
│   │   │   └── Exceptions/               # Domain exceptions
│   │   └── Events/                       # DomainEventDispatcher
│   ├── FinChart.Modules.MarketData/      # Market data module
│   │   ├── Domain/
│   │   │   ├── Entities/                 # Candle, Trade
│   │   │   ├── Events/                   # CandleUpdatedEvent, TradeReceivedEvent
│   │   │   └── Repositories/             # IMarketDataRepository
│   │   ├── Application/
│   │   │   ├── Services/                 # MarketDataService
│   │   │   └── DTOs/                     # Data transfer objects
│   │   └── Infrastructure/
│   │       ├── Connectors/               # BinanceConnector, BybitConnector, CoinbaseConnector
│   │       ├── WebSockets/               # WebSocket clients
│   │       └── Persistence/              # MarketDataDbContext, Repository
│   ├── FinChart.Modules.OrderBook/       # Order book module
│   ├── FinChart.Modules.Charts/          # Charts module
│   ├── FinChart.Modules.Analytics/       # Analytics module
│   ├── FinChart.Modules.Caching/         # Caching module
│   ├── FinChart.Modules.Persistence/     # Persistence module
│   ├── FinChart.Modules.Notifications/   # Notifications module
│   └── FinChart.Api/                     # API entry point
├── frontend/                             # Angular application (to be created)
├── docker/
│   ├── timescaledb/
│   │   └── init-scripts/
│   │       └── 001-create-hypertables.sql
│   └── redis/
│       └── redis.conf
├── docker-compose.yml
└── FinChart.sln

## Database Schema

### TimescaleDB Hypertables

**market_data schema:**
- `candles` - OHLCV data (1-day chunks, 30-day retention)
- `trades` - Individual trades (1-day chunks, 7-day retention)
- `candles_1h` - Continuous aggregate (1h candles from 1m)
- `candles_1d` - Continuous aggregate (1d candles from 1h)

**orderbook schema:**
- `snapshots` - Order book snapshots (1-hour chunks, 3-day retention)

**analytics schema:**
- `anchor_points` - User-defined anchor points for return calculations
- `returns` - Return calculations (1-day chunks, 90-day retention)
- `top_cryptos` - Top 200 tracked cryptocurrencies

## Getting Started

### Prerequisites

- Docker & Docker Compose
- .NET 7 SDK (for local development)
- Node.js 18+ (for frontend development)

### Quick Start with Docker

```bash
# Start all services
docker-compose up --build

# Access the application
# Frontend: http://localhost:4200
# API: http://localhost:5000
# Redis Commander: http://localhost:8081 (with --profile dev)
```

### Development Setup

**Backend:**

```bash
# Restore packages
dotnet restore

# Build solution
dotnet build

# Run API (requires TimescaleDB and Redis running)
cd src/FinChart.Api
dotnet run
```

**Start Infrastructure Only:**

```bash
# Start only TimescaleDB and Redis for local development
docker-compose up timescaledb redis
```

**Frontend:**

```bash
cd frontend
npm install
npm start

# Access at http://localhost:4200
```

## Configuration

### Environment Variables

**API (docker-compose.yml):**
- `DB_PASSWORD` - Database password (default: dev_password)
- `ConnectionStrings__TimescaleDb` - PostgreSQL connection string
- `ConnectionStrings__Redis` - Redis connection string
- `Binance__WsEndpoint` - Binance WebSocket endpoint
- `Bybit__WsEndpoint` - Bybit WebSocket endpoint
- `Coinbase__WsEndpoint` - Coinbase WebSocket endpoint

## Development Roadmap

### Phase 1: Foundation ✅ COMPLETED
- [x] .NET solution structure (9 projects)
- [x] Docker infrastructure (docker-compose.yml)
- [x] TimescaleDB initialization (hypertables, continuous aggregates)
- [x] Redis configuration
- [x] Core module (interfaces, value objects, events)
- [x] NuGet packages (EF Core, Npgsql, StackExchange.Redis)

### Phase 2: Market Data Module 🚧 IN PROGRESS
- [x] Domain entities (Candle, Trade)
- [x] Domain events (CandleUpdatedEvent, TradeReceivedEvent)
- [x] Repository interfaces
- [ ] Binance WebSocket connector
- [ ] Bybit WebSocket connector
- [ ] Coinbase WebSocket connector
- [ ] Data normalization service
- [ ] Persistence layer (DbContext, Repository)
- [ ] Application services
- [ ] API controllers and background services

### Phase 3: Caching & Real-Time Notifications 📋 PLANNED
- [ ] Redis caching layer
- [ ] SignalR hubs
- [ ] Real-time data broadcasting

### Phase 4: Charts Module 📋 PLANNED
- [ ] Candle aggregation service
- [ ] Timeframe conversion
- [ ] Chart API endpoints

### Phase 5: Order Book Module 📋 PLANNED
- [ ] Order book domain
- [ ] Heatmap generation
- [ ] Order book persistence

### Phase 6: Analytics Module 📋 PLANNED
- [ ] Return calculation service
- [ ] Spaghetti chart data generation
- [ ] Anchor point management
- [ ] Top 200 crypto tracking

### Phase 7-11: Angular Frontend 📋 PLANNED
- [ ] Project setup and core services
- [ ] Candlestick chart component
- [ ] Order book heatmap component
- [ ] Spaghetti chart component
- [ ] Main dashboard with resizable panels

### Phase 12: Docker Integration 📋 PLANNED
- [ ] Multi-stage Dockerfiles
- [ ] Production-ready docker-compose
- [ ] End-to-end testing

## API Endpoints (Planned)

### Market Data
- `GET /api/marketdata/candles` - Get historical candles
- `GET /api/marketdata/symbols` - List available symbols

### Charts
- `GET /api/charts/{symbol}/candles` - Get chart data with timeframes

### Order Book
- `GET /api/orderbook/{symbol}/current` - Current order book
- `GET /api/orderbook/{symbol}/heatmap` - Historical heatmap data

### Analytics
- `GET /api/analytics/spaghetti` - Spaghetti chart data
- `POST /api/analytics/anchor-points` - Create anchor point
- `GET /api/analytics/anchor-points` - List anchor points
- `PUT /api/analytics/anchor-points/{id}` - Update anchor point
- `DELETE /api/analytics/anchor-points/{id}` - Delete anchor point

### SignalR Hubs
- `/hubs/marketdata` - Real-time candle updates
- `/hubs/orderbook` - Real-time order book updates
- `/hubs/chart` - Real-time chart updates

## Performance Considerations

- **SignalR Message Batching**: Throttle to 1 update/sec per symbol
- **TimescaleDB Compression**: Compress data older than 3 days
- **Redis TTLs**: Prevent unbounded memory growth
- **Highcharts Turbo Mode**: For rendering 200 lines in spaghetti chart
- **Continuous Aggregates**: Automatic timeframe aggregation

## Architecture Decisions

1. **Modulith over Microservices** - Simpler deployment, can migrate later
2. **SignalR for Frontend, Raw WebSockets for Exchanges** - Best tool for each job
3. **DbContext per Module** - Clear boundaries, easier to extract
4. **TimescaleDB Continuous Aggregates** - Automatic timeframe aggregation
5. **Redis for Hot Cache, TimescaleDB for Historical** - Performance + persistence
6. **JSONB for Order Book Storage** - Flexible schema, fast writes

## Contributing

This is a personal project for learning and experimentation.

## License

MIT License

## Acknowledgments

- Inspired by TradingView, Market Monkey Terminal, and Aggr
- Built with modern .NET and Angular best practices
- TimescaleDB for excellent time-series capabilities
