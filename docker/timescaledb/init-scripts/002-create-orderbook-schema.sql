-- Create orderbook schema and tables for order book snapshots

-- Create orderbook schema
CREATE SCHEMA IF NOT EXISTS orderbook;

-- Create order_book_snapshots table
CREATE TABLE IF NOT EXISTS orderbook.order_book_snapshots (
    id BIGSERIAL PRIMARY KEY,
    time TIMESTAMPTZ NOT NULL,
    symbol VARCHAR(20) NOT NULL,
    exchange VARCHAR(20) NOT NULL,
    bids JSONB NOT NULL,
    asks JSONB NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Convert to hypertable (1 hour chunks for order book data)
SELECT create_hypertable(
    'orderbook.order_book_snapshots',
    'time',
    chunk_time_interval => INTERVAL '1 hour',
    if_not_exists => TRUE
);

-- Create indexes for faster queries
CREATE INDEX IF NOT EXISTS idx_orderbook_symbol_exchange_time
    ON orderbook.order_book_snapshots (symbol, exchange, time DESC);

CREATE INDEX IF NOT EXISTS idx_orderbook_time
    ON orderbook.order_book_snapshots (time DESC);

-- Add retention policy: keep order book snapshots for 3 days
SELECT add_retention_policy(
    'orderbook.order_book_snapshots',
    INTERVAL '3 days',
    if_not_exists => TRUE
);

-- Add compression policy: compress chunks older than 1 hour
SELECT add_compression_policy(
    'orderbook.order_book_snapshots',
    INTERVAL '1 hour',
    if_not_exists => TRUE
);

COMMENT ON TABLE orderbook.order_book_snapshots IS 'Order book snapshots for heatmap visualization';
COMMENT ON COLUMN orderbook.order_book_snapshots.bids IS 'Bid levels as JSON array: [{"price": 50000.0, "quantity": 1.5}, ...]';
COMMENT ON COLUMN orderbook.order_book_snapshots.asks IS 'Ask levels as JSON array: [{"price": 50100.0, "quantity": 2.0}, ...]';
