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
- .NET 8 (ASP.NET Core Web API)
- Entity Framework Core 8.0
- Npgsql (PostgreSQL/TimescaleDB driver)
- StackExchange.Redis
- SignalR

**Frontend:**
- Angular 17 (standalone components)
- Highcharts & Highcharts Stock (charting library)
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
├── frontend/                             # Angular 17 application
│   ├── src/
│   │   ├── app/
│   │   │   ├── core/
│   │   │   │   └── services/           # SignalRService, ApiService
│   │   │   ├── features/
│   │   │   │   ├── charts/             # Candlestick chart components
│   │   │   │   ├── orderbook/          # Order book heatmap components
│   │   │   │   ├── spaghetti/          # Spaghetti chart components
│   │   │   │   └── dashboard/          # Main dashboard component
│   │   │   └── shared/
│   │   │       └── components/         # ResizablePanelComponent
│   ├── Dockerfile                      # Multi-stage build with nginx
│   └── nginx.conf                      # SPA routing + API proxy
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

- Docker Desktop (or Docker Engine + Docker Compose)
- At least 4GB RAM available for containers
- Ports 4200, 5000, 5433, and 6379 available

### Quick Start with Docker

```bash
# 1. Clone the repository
git clone https://github.com/cmdellinger/modulith-spaghetti.git
cd modulith-spaghetti

# 2. Configure environment (optional - uses dev_password by default)
cp .env.example .env
# Edit .env to set DB_PASSWORD if desired

# 3. Start all services
docker-compose up --build

# Wait for all services to be healthy (2-5 minutes on first run)
# Watch the logs for "Application started" messages

# 4. Access the application
# Frontend: http://localhost:4200
# API: http://localhost:5000
# API Health: http://localhost:5000/health
# TimescaleDB: localhost:5433
# Redis: localhost:6379
```

**📖 For detailed deployment instructions, troubleshooting, and production setup, see [DOCKER.md](DOCKER.md)**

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

Create a `.env` file in the root directory (see `.env.example`):

```env
# Database password (default: dev_password)
DB_PASSWORD=your_secure_password

# Optional: Override default exchange WebSocket endpoints
# BINANCE_WS_ENDPOINT=wss://stream.binance.com:9443/ws
# BYBIT_WS_ENDPOINT=wss://stream.bybit.com/v5/public/linear
# COINBASE_WS_ENDPOINT=wss://ws-feed.exchange.coinbase.com
```

**Docker Compose Environment Variables:**
- `ConnectionStrings__DefaultConnection` - PostgreSQL connection string (auto-configured)
- `Redis__ConnectionString` - Redis connection string (auto-configured)
- `Cors__AllowedOrigins` - Frontend origins for CORS (auto-configured)
- Exchange WebSocket endpoints (defaults provided)

## Usage

Once the application is running:

1. **Access the Dashboard**: Navigate to http://localhost:4200
2. **Add Panels**: Click "Add Panel" and select a chart type
3. **Rearrange Layout**: Drag panels by the handle icon, resize from corners
4. **Create Anchor Points**: In the Spaghetti chart, use the anchor point controls
5. **Change Timeframes**: In candlestick charts, select different timeframes
6. **View Real-Time Data**: All charts update automatically via WebSocket

**Default Layout:**
- Spaghetti Chart (top) - 200 crypto returns
- Candlestick Chart (bottom left) - BTC/USDT with 1h timeframe
- Order Book Heatmap (bottom right) - BTC/USDT depth

**Panel Controls:**
- **Drag Handle** (top-left corner) - Move panel
- **Resize Handle** (bottom-right corner) - Resize panel
- **Close Button** (top-right corner) - Remove panel

## Development Roadmap

### Phase 1: Foundation ✅ COMPLETED
- [x] .NET solution structure (9 projects)
- [x] Docker infrastructure (docker-compose.yml)
- [x] TimescaleDB initialization (hypertables, continuous aggregates)
- [x] Redis configuration
- [x] Core module (interfaces, value objects, events)
- [x] NuGet packages (EF Core, Npgsql, StackExchange.Redis)

### Phase 2: Market Data Module ✅ COMPLETED
- [x] Domain entities (Candle, Trade)
- [x] Domain events (CandleUpdatedEvent, TradeReceivedEvent)
- [x] Repository interfaces
- [x] Binance WebSocket connector
- [x] Bybit WebSocket connector
- [x] Coinbase WebSocket connector
- [x] Data normalization service
- [x] Persistence layer (DbContext, Repository)
- [x] Application services
- [x] API controllers and background services

### Phase 3: Caching & Real-Time Notifications ✅ COMPLETED
- [x] Redis caching layer
- [x] SignalR hubs (MarketDataHub, ChartHub, OrderBookHub)
- [x] Real-time data broadcasting
- [x] Event handlers for notifications

### Phase 4: Charts Module ✅ COMPLETED
- [x] Candle aggregation service
- [x] Timeframe conversion (1m, 5m, 15m, 1h, 4h, 1d)
- [x] Chart API endpoints
- [x] Chart data service

### Phase 5: Order Book Module ✅ COMPLETED
- [x] Order book domain
- [x] Heatmap generation
- [x] Order book persistence
- [x] API endpoints

### Phase 6: Analytics Module ✅ COMPLETED
- [x] Return calculation service
- [x] Spaghetti chart data generation
- [x] Anchor point management (CRUD)
- [x] Top 200 crypto tracking
- [x] Analytics API endpoints

### Phase 7: Angular Frontend Foundation ✅ COMPLETED
- [x] Angular 17 project setup with routing
- [x] Core services (SignalRService, ApiService)
- [x] Multi-hub SignalR connection management
- [x] Resizable panel component with Angular CDK

### Phase 8: Candlestick Charts ✅ COMPLETED
- [x] Candlestick chart component (Highcharts Stock)
- [x] Real-time candle updates via SignalR
- [x] Timeframe selector (1m, 5m, 15m, 1h, 4h, 1d)
- [x] OHLC data with volume bars

### Phase 9: Order Book Heatmaps ✅ COMPLETED
- [x] Order book heatmap component
- [x] Historical depth visualization
- [x] Real-time order book updates
- [x] Bid/ask spread display

### Phase 10: Spaghetti Chart ✅ COMPLETED
- [x] Spaghetti chart component (200 crypto lines)
- [x] Anchor point controls component
- [x] CRUD operations for anchor points
- [x] Color-coded performance visualization

### Phase 11: Dashboard Integration ✅ COMPLETED
- [x] Main dashboard component
- [x] Draggable panels (Angular CDK Drag & Drop)
- [x] Resizable panels with live updates
- [x] Panel type selector
- [x] Layout persistence (localStorage)
- [x] Add/Remove panel functionality

### Phase 12: Docker Integration ✅ COMPLETED
- [x] Multi-stage Dockerfiles (backend & frontend)
- [x] Production-ready docker-compose
- [x] Health checks for all services
- [x] nginx configuration with API proxy
- [x] Volume persistence
- [x] Comprehensive deployment documentation

**🎉 ALL PHASES COMPLETE - PROJECT IS PRODUCTION READY!**

## Key Features Implemented

### Dashboard
- **Draggable Panels**: Reposition panels anywhere on the workspace using Angular CDK
- **Resizable Panels**: Resize panels dynamically with live updates
- **Panel Management**: Add/remove panels of different types (Candlestick, Heatmap, Spaghetti)
- **Layout Persistence**: Dashboard state automatically saves to localStorage
- **Responsive Design**: Mobile-friendly interface with adaptive layouts

### Candlestick Charts
- **Multiple Timeframes**: 1m, 5m, 15m, 1h, 4h, 1d candle aggregation
- **Real-Time Updates**: Live candle updates via SignalR WebSocket
- **Interactive Charts**: Zoom, pan, crosshair with Highcharts Stock
- **Volume Bars**: OHLC data with volume visualization
- **Multi-Exchange**: Support for Binance, Bybit, and Coinbase

### Order Book Heatmaps
- **Depth Visualization**: Historical and current order book depth
- **Bid/Ask Heatmap**: Color-coded liquidity levels
- **Real-Time Updates**: Live order book changes via SignalR
- **Best Price Display**: Current best bid, ask, and spread

### Spaghetti Charts
- **200 Cryptocurrency Returns**: Track returns of top 200 cryptos simultaneously
- **Custom Anchor Points**: Create, edit, delete anchor points for return calculations
- **Color-Coded Performance**: Top performers (green), bottom performers (red), varied colors
- **Interactive Legend**: Hover to highlight specific cryptocurrency
- **Time-Series Returns**: Percentage returns from anchor point

### Real-Time Data
- **SignalR Integration**: Three hubs (marketdata, charts, orderbook)
- **Automatic Reconnection**: Exponential backoff on connection loss
- **Multi-Hub Support**: Independent connection management per data type
- **WebSocket Streams**: Direct connections to exchange WebSocket APIs

### Data Storage
- **TimescaleDB**: Hypertables with automatic partitioning for time-series data
- **Continuous Aggregates**: Automatic timeframe rollups (1m → 1h → 1d)
- **Data Retention**: Configurable retention policies per data type
- **Redis Caching**: Hot data cache with streams for multi-exchange aggregation

## API Endpoints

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
- `/hubs/marketdata` - Real-time market data updates
- `/hubs/charts` - Real-time chart updates
- `/hubs/orderbook` - Real-time order book updates

### Health Checks
- `GET /health` - API health status (Docker health check)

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
