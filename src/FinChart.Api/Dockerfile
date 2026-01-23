# Multi-stage Dockerfile for FinChart API
# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files
COPY ["FinChart.sln", "./"]
COPY ["src/FinChart.Core/FinChart.Core.csproj", "src/FinChart.Core/"]
COPY ["src/FinChart.Modules.MarketData/FinChart.Modules.MarketData.csproj", "src/FinChart.Modules.MarketData/"]
COPY ["src/FinChart.Modules.OrderBook/FinChart.Modules.OrderBook.csproj", "src/FinChart.Modules.OrderBook/"]
COPY ["src/FinChart.Modules.Charts/FinChart.Modules.Charts.csproj", "src/FinChart.Modules.Charts/"]
COPY ["src/FinChart.Modules.Analytics/FinChart.Modules.Analytics.csproj", "src/FinChart.Modules.Analytics/"]
COPY ["src/FinChart.Modules.Caching/FinChart.Modules.Caching.csproj", "src/FinChart.Modules.Caching/"]
COPY ["src/FinChart.Modules.Persistence/FinChart.Modules.Persistence.csproj", "src/FinChart.Modules.Persistence/"]
COPY ["src/FinChart.Modules.Notifications/FinChart.Modules.Notifications.csproj", "src/FinChart.Modules.Notifications/"]
COPY ["src/FinChart.Api/FinChart.Api.csproj", "src/FinChart.Api/"]

# Restore dependencies
RUN dotnet restore "src/FinChart.Api/FinChart.Api.csproj"

# Copy all source files
COPY . .

# Build the application
WORKDIR "/src/src/FinChart.Api"
RUN dotnet build "FinChart.Api.csproj" -c Release -o /app/build

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "FinChart.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Copy published application
COPY --from=publish /app/publish .

# Set environment variables
ENV ASPNETCORE_URLS=http://+:5000
ENV ASPNETCORE_ENVIRONMENT=Production

# Expose port
EXPOSE 5000

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=60s --retries=3 \
    CMD curl -f http://localhost:5000/health || exit 1

# Run the application
ENTRYPOINT ["dotnet", "FinChart.Api.dll"]
