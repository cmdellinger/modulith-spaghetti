# Docker Deployment Guide

This guide explains how to deploy the FinChart application using Docker and Docker Compose.

## Prerequisites

- Docker Desktop (or Docker Engine + Docker Compose)
- At least 4GB RAM available for containers
- Ports 4200, 5000, 5433, and 6379 available on your host

## Quick Start

### 1. Clone the Repository

```bash
git clone https://github.com/cmdellinger/modulith-spaghetti.git
cd modulith-spaghetti
```

### 2. Configure Environment Variables

Copy the example environment file:

```bash
cp .env.example .env
```

Edit `.env` and set your database password:

```env
DB_PASSWORD=your_secure_password_here
```

### 3. Start All Services

```bash
docker-compose up --build
```

This will:
- Build the .NET API (takes 2-3 minutes on first run)
- Build the Angular frontend (takes 3-4 minutes on first run)
- Start TimescaleDB with initialization scripts
- Start Redis with custom configuration
- Run database migrations automatically

### 4. Access the Application

Once all services are healthy:

- **Frontend**: http://localhost:4200
- **API**: http://localhost:5000
- **API Health**: http://localhost:5000/health
- **Swagger**: http://localhost:5000/swagger (Development only)
- **TimescaleDB**: localhost:5433
- **Redis**: localhost:6379

## Architecture

### Services

1. **timescaledb** - PostgreSQL with TimescaleDB extension
   - Stores historical time-series data (candles, trades, order books)
   - Hypertables with automatic partitioning
   - Continuous aggregates for timeframe rollups
   - Volume: `timescale_data` (persists data)

2. **redis** - Redis cache and message broker
   - Real-time data cache
   - Streams for multi-exchange aggregation
   - Volume: `redis_data` (persists data)

3. **api** - .NET 8 API
   - SignalR hubs for real-time WebSocket communication
   - REST API for historical data
   - Background services for exchange data collection
   - Health endpoint: `/health`

4. **frontend** - Angular 17 SPA with nginx
   - Dashboard with draggable/resizable panels
   - Real-time candlestick charts
   - Order book heatmaps
   - Spaghetti chart (200 crypto returns)
   - Health endpoint: `/health`

### Service Dependencies

```
frontend → api → timescaledb
                → redis
```

All services have health checks and will wait for dependencies to be healthy before starting.

## Docker Commands

### Start Services (Detached)

```bash
docker-compose up -d
```

### View Logs

```bash
# All services
docker-compose logs -f

# Specific service
docker-compose logs -f api
docker-compose logs -f frontend
```

### Stop Services

```bash
docker-compose down
```

### Stop and Remove Volumes (Delete All Data)

```bash
docker-compose down -v
```

### Rebuild Specific Service

```bash
# Rebuild API
docker-compose up -d --build api

# Rebuild Frontend
docker-compose up -d --build frontend
```

### Check Service Status

```bash
docker-compose ps
```

### Execute Commands in Containers

```bash
# Access TimescaleDB
docker-compose exec timescaledb psql -U finchart_user -d finchart

# Access Redis CLI
docker-compose exec redis redis-cli

# Access API container
docker-compose exec api /bin/bash
```

## Health Checks

All services include health checks:

- **TimescaleDB**: `pg_isready` check every 10s
- **Redis**: `redis-cli ping` check every 10s
- **API**: HTTP GET `/health` every 30s (60s start period)
- **Frontend**: HTTP GET `/health` every 30s (10s start period)

View health status:

```bash
docker-compose ps
```

Healthy services will show `healthy` in the status column.

## Data Persistence

Data is persisted in Docker volumes:

- `timescale_data` - Database files (survives container restarts)
- `redis_data` - Redis snapshots (survives container restarts)

To delete all data:

```bash
docker-compose down -v
```

To backup TimescaleDB:

```bash
docker-compose exec timescaledb pg_dump -U finchart_user finchart > backup.sql
```

## Troubleshooting

### Service Won't Start

1. Check logs: `docker-compose logs <service-name>`
2. Check health status: `docker-compose ps`
3. Verify ports are not in use: `lsof -i :4200` (Mac/Linux)

### Database Connection Errors

1. Ensure TimescaleDB is healthy: `docker-compose ps timescaledb`
2. Check database logs: `docker-compose logs timescaledb`
3. Verify migrations ran: `docker-compose logs api | grep Migration`

### Frontend Can't Connect to API

1. Check API health: `curl http://localhost:5000/health`
2. Check nginx logs: `docker-compose logs frontend`
3. Verify CORS configuration in `Program.cs`

### Build Failures

1. Clean Docker cache: `docker system prune -a`
2. Rebuild from scratch: `docker-compose build --no-cache`
3. Check Dockerfile syntax

### Out of Memory

Increase Docker Desktop memory allocation:
- Docker Desktop → Settings → Resources → Memory
- Recommended: 4GB minimum

## Development vs Production

### Development (Optional Redis Commander)

Start with Redis Commander for development:

```bash
docker-compose --profile dev up
```

Access Redis Commander at http://localhost:8081

### Production Considerations

For production deployment:

1. Use secrets management for `DB_PASSWORD`
2. Configure proper SSL/TLS certificates
3. Use external load balancer for high availability
4. Configure TimescaleDB compression and retention policies
5. Set up monitoring (Prometheus/Grafana)
6. Configure log aggregation
7. Use Docker Swarm or Kubernetes for orchestration

## Network

All services communicate on the `finchart-network` bridge network.

Service hostnames within the network:
- `timescaledb:5432`
- `redis:6379`
- `api:5000`
- `frontend:80`

## Scaling

Currently configured for single-instance deployment. For horizontal scaling:

1. Add a load balancer (nginx, HAProxy)
2. Configure Redis for session storage
3. Use SignalR backplane (Redis or Azure SignalR)
4. Add multiple API replicas
5. Consider read replicas for TimescaleDB

Example scaling API:

```bash
docker-compose up -d --scale api=3
```

(Requires load balancer configuration)

## Cleanup

Remove all FinChart resources:

```bash
# Stop and remove containers, networks, volumes
docker-compose down -v

# Remove images
docker rmi finchart-api finchart-frontend

# Prune unused Docker resources
docker system prune -a
```

## Support

For issues, see:
- GitHub Issues: https://github.com/cmdellinger/modulith-spaghetti/issues
- Application Logs: `docker-compose logs`
- Health Endpoints: http://localhost:5000/health, http://localhost:4200/health
