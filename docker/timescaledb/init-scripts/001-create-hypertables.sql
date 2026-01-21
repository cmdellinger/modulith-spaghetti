-- FinChart Database Initialization Script
-- Creates schemas, tables, hypertables, and policies for TimescaleDB

-- Enable TimescaleDB extension
CREATE EXTENSION IF NOT EXISTS timescaledb;

-- Create schemas
CREATE SCHEMA IF NOT EXISTS market_data;
CREATE SCHEMA IF NOT EXISTS orderbook;
CREATE SCHEMA IF NOT EXISTS analytics;

-- ============================================================================
-- MARKET DATA SCHEMA
-- ============================================================================

-- Candles Table (Hypertable for OHLCV data)
CREATE TABLE market_data.candles (
    id BIGSERIAL NOT NULL,
    time TIMESTAMPTZ NOT NULL,
    symbol VARCHAR(20) NOT NULL,
    exchange VARCHAR(20) NOT NULL,
    timeframe VARCHAR(10) NOT NULL,
    open DECIMAL(18,8) NOT NULL,
    high DECIMAL(18,8) NOT NULL,
    low DECIMAL(18,8) NOT NULL,
    close DECIMAL(18,8) NOT NULL,
    volume DECIMAL(18,8) NOT NULL,
    quote_volume DECIMAL(18,8),
    number_of_trades INT,
    created_at TIMESTAMPTZ DEFAULT NOW()
);

-- Convert to hypertable with 1-day chunks
SELECT create_hypertable(
    'market_data.candles',
    'time',
    chunk_time_interval => INTERVAL '1 day',
    if_not_exists => TRUE
);

-- Create composite index for efficient queries
CREATE INDEX idx_candles_symbol_exchange_time
ON market_data.candles (symbol, exchange, timeframe, time DESC);

CREATE INDEX idx_candles_time ON market_data.candles (time DESC);

-- Trades Table (Hypertable for individual trades)
CREATE TABLE market_data.trades (
    id BIGSERIAL NOT NULL,
    time TIMESTAMPTZ NOT NULL,
    symbol VARCHAR(20) NOT NULL,
    exchange VARCHAR(20) NOT NULL,
    trade_id VARCHAR(50) NOT NULL,
    price DECIMAL(18,8) NOT NULL,
    quantity DECIMAL(18,8) NOT NULL,
    is_buyer_maker BOOLEAN,
    created_at TIMESTAMPTZ DEFAULT NOW()
);

-- Convert to hypertable with 1-day chunks
SELECT create_hypertable(
    'market_data.trades',
    'time',
    chunk_time_interval => INTERVAL '1 day',
    if_not_exists => TRUE
);

-- Create indexes for trades
CREATE INDEX idx_trades_symbol_exchange_time
ON market_data.trades (symbol, exchange, time DESC);

CREATE INDEX idx_trades_trade_id
ON market_data.trades (exchange, trade_id);

-- Continuous Aggregate for 1h candles from 1m candles
CREATE MATERIALIZED VIEW market_data.candles_1h
WITH (timescaledb.continuous) AS
SELECT
    time_bucket('1 hour', time) AS time,
    symbol,
    exchange,
    '1h' as timeframe,
    first(open, time) as open,
    max(high) as high,
    min(low) as low,
    last(close, time) as close,
    sum(volume) as volume,
    sum(quote_volume) as quote_volume,
    sum(number_of_trades) as number_of_trades
FROM market_data.candles
WHERE timeframe = '1m'
GROUP BY time_bucket('1 hour', time), symbol, exchange;

-- Continuous Aggregate for 1d candles from 1h candles
CREATE MATERIALIZED VIEW market_data.candles_1d
WITH (timescaledb.continuous) AS
SELECT
    time_bucket('1 day', time) AS time,
    symbol,
    exchange,
    '1d' as timeframe,
    first(open, time) as open,
    max(high) as high,
    min(low) as low,
    last(close, time) as close,
    sum(volume) as volume,
    sum(quote_volume) as quote_volume,
    sum(number_of_trades) as number_of_trades
FROM market_data.candles_1h
GROUP BY time_bucket('1 day', time), symbol, exchange;

-- ============================================================================
-- ORDERBOOK SCHEMA
-- ============================================================================

-- Order Book Snapshots (Hypertable)
CREATE TABLE orderbook.snapshots (
    id BIGSERIAL NOT NULL,
    time TIMESTAMPTZ NOT NULL,
    symbol VARCHAR(20) NOT NULL,
    exchange VARCHAR(20) NOT NULL,
    bids JSONB NOT NULL,
    asks JSONB NOT NULL,
    created_at TIMESTAMPTZ DEFAULT NOW()
);

-- Convert to hypertable with 1-hour chunks
SELECT create_hypertable(
    'orderbook.snapshots',
    'time',
    chunk_time_interval => INTERVAL '1 hour',
    if_not_exists => TRUE
);

-- Create indexes for order book snapshots
CREATE INDEX idx_orderbook_symbol_exchange_time
ON orderbook.snapshots (symbol, exchange, time DESC);

-- GIN index for JSONB data (enables efficient queries on bids/asks)
CREATE INDEX idx_orderbook_bids ON orderbook.snapshots USING GIN (bids);
CREATE INDEX idx_orderbook_asks ON orderbook.snapshots USING GIN (asks);

-- ============================================================================
-- ANALYTICS SCHEMA
-- ============================================================================

-- Anchor Points (Regular Table - not time-series)
CREATE TABLE analytics.anchor_points (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name VARCHAR(100) NOT NULL,
    anchor_time TIMESTAMPTZ NOT NULL,
    description TEXT,
    is_active BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMPTZ DEFAULT NOW(),
    updated_at TIMESTAMPTZ DEFAULT NOW()
);

-- Create indexes for anchor points
CREATE INDEX idx_anchor_points_active ON analytics.anchor_points (is_active, anchor_time);
CREATE INDEX idx_anchor_points_time ON analytics.anchor_points (anchor_time DESC);

-- Return Calculations (Hypertable)
CREATE TABLE analytics.returns (
    id BIGSERIAL NOT NULL,
    time TIMESTAMPTZ NOT NULL,
    symbol VARCHAR(20) NOT NULL,
    exchange VARCHAR(20) NOT NULL,
    anchor_point_id UUID REFERENCES analytics.anchor_points(id) ON DELETE CASCADE,
    return_percent DECIMAL(10,4) NOT NULL,
    base_price DECIMAL(18,8) NOT NULL,
    current_price DECIMAL(18,8) NOT NULL,
    created_at TIMESTAMPTZ DEFAULT NOW()
);

-- Convert to hypertable with 1-day chunks
SELECT create_hypertable(
    'analytics.returns',
    'time',
    chunk_time_interval => INTERVAL '1 day',
    if_not_exists => TRUE
);

-- Create indexes for returns
CREATE INDEX idx_returns_anchor_time
ON analytics.returns (anchor_point_id, time DESC);

CREATE INDEX idx_returns_symbol_exchange_time
ON analytics.returns (symbol, exchange, time DESC);

-- Top 200 Crypto Tracking (Regular Table - updated periodically)
CREATE TABLE analytics.top_cryptos (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    symbol VARCHAR(20) NOT NULL,
    exchange VARCHAR(20) NOT NULL,
    rank INT NOT NULL,
    market_cap DECIMAL(18,2),
    volume_24h DECIMAL(18,2),
    snapshot_time TIMESTAMPTZ NOT NULL,
    created_at TIMESTAMPTZ DEFAULT NOW()
);

-- Create indexes for top cryptos
CREATE INDEX idx_top_cryptos_snapshot ON analytics.top_cryptos (snapshot_time DESC, rank);
CREATE INDEX idx_top_cryptos_symbol ON analytics.top_cryptos (symbol, exchange, snapshot_time DESC);

-- ============================================================================
-- DATA RETENTION POLICIES
-- ============================================================================

-- Retain raw 1m candles for 30 days
SELECT add_retention_policy('market_data.candles', INTERVAL '30 days', if_not_exists => TRUE);

-- Retain trade data for 7 days
SELECT add_retention_policy('market_data.trades', INTERVAL '7 days', if_not_exists => TRUE);

-- Retain order book snapshots for 3 days
SELECT add_retention_policy('orderbook.snapshots', INTERVAL '3 days', if_not_exists => TRUE);

-- Retain return calculations for 90 days
SELECT add_retention_policy('analytics.returns', INTERVAL '90 days', if_not_exists => TRUE);

-- ============================================================================
-- COMPRESSION POLICIES
-- ============================================================================

-- Enable compression on hypertables first
ALTER TABLE market_data.candles SET (timescaledb.compress = true);
ALTER TABLE market_data.trades SET (timescaledb.compress = true);
ALTER TABLE orderbook.snapshots SET (timescaledb.compress = true);
ALTER TABLE analytics.returns SET (timescaledb.compress = true);

-- Compress candle data older than 3 days
SELECT add_compression_policy('market_data.candles', INTERVAL '3 days', if_not_exists => TRUE);

-- Compress trade data older than 1 day
SELECT add_compression_policy('market_data.trades', INTERVAL '1 day', if_not_exists => TRUE);

-- Compress order book snapshots older than 1 day
SELECT add_compression_policy('orderbook.snapshots', INTERVAL '1 day', if_not_exists => TRUE);

-- Compress return calculations older than 7 days
SELECT add_compression_policy('analytics.returns', INTERVAL '7 days', if_not_exists => TRUE);

-- ============================================================================
-- CONTINUOUS AGGREGATE REFRESH POLICIES
-- ============================================================================

-- Automatically refresh 1h candles aggregate every 5 minutes
SELECT add_continuous_aggregate_policy('market_data.candles_1h',
    start_offset => INTERVAL '3 hours',
    end_offset => INTERVAL '1 minute',
    schedule_interval => INTERVAL '5 minutes',
    if_not_exists => TRUE
);

-- Automatically refresh 1d candles aggregate every hour
SELECT add_continuous_aggregate_policy('market_data.candles_1d',
    start_offset => INTERVAL '3 days',
    end_offset => INTERVAL '1 hour',
    schedule_interval => INTERVAL '1 hour',
    if_not_exists => TRUE
);

-- ============================================================================
-- GRANT PERMISSIONS
-- ============================================================================

-- Grant all privileges on schemas
GRANT ALL ON SCHEMA market_data TO finchart_user;
GRANT ALL ON SCHEMA orderbook TO finchart_user;
GRANT ALL ON SCHEMA analytics TO finchart_user;

-- Grant all privileges on tables
GRANT ALL ON ALL TABLES IN SCHEMA market_data TO finchart_user;
GRANT ALL ON ALL TABLES IN SCHEMA orderbook TO finchart_user;
GRANT ALL ON ALL TABLES IN SCHEMA analytics TO finchart_user;

-- Grant all privileges on sequences
GRANT ALL ON ALL SEQUENCES IN SCHEMA market_data TO finchart_user;
GRANT ALL ON ALL SEQUENCES IN SCHEMA orderbook TO finchart_user;
GRANT ALL ON ALL SEQUENCES IN SCHEMA analytics TO finchart_user;

-- ============================================================================
-- UTILITY FUNCTIONS
-- ============================================================================

-- Function to get the latest price for a symbol
CREATE OR REPLACE FUNCTION analytics.get_latest_price(
    p_symbol VARCHAR(20),
    p_exchange VARCHAR(20)
)
RETURNS DECIMAL(18,8) AS $$
    SELECT close
    FROM market_data.candles
    WHERE symbol = p_symbol
      AND exchange = p_exchange
      AND timeframe = '1m'
    ORDER BY time DESC
    LIMIT 1;
$$ LANGUAGE SQL;

-- Function to calculate return percentage
CREATE OR REPLACE FUNCTION analytics.calculate_return(
    base_price DECIMAL(18,8),
    current_price DECIMAL(18,8)
)
RETURNS DECIMAL(10,4) AS $$
    SELECT CASE
        WHEN base_price = 0 THEN 0
        ELSE ((current_price - base_price) / base_price * 100)::DECIMAL(10,4)
    END;
$$ LANGUAGE SQL IMMUTABLE;

-- ============================================================================
-- COMPLETION MESSAGE
-- ============================================================================

DO $$
BEGIN
    RAISE NOTICE 'FinChart database initialization complete!';
    RAISE NOTICE 'Schemas created: market_data, orderbook, analytics';
    RAISE NOTICE 'Hypertables: candles, trades, orderbook.snapshots, returns';
    RAISE NOTICE 'Continuous aggregates: candles_1h, candles_1d';
    RAISE NOTICE 'Retention and compression policies applied';
END $$;
