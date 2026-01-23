-- Create analytics schema and tables for anchor points and crypto returns

-- Create analytics schema
CREATE SCHEMA IF NOT EXISTS analytics;

-- Create anchor_points table
CREATE TABLE IF NOT EXISTS analytics.anchor_points (
    id UUID PRIMARY KEY,
    name VARCHAR(100) NOT NULL,
    anchor_time TIMESTAMPTZ NOT NULL,
    description TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_anchor_points_anchor_time
    ON analytics.anchor_points (anchor_time DESC);

-- Create crypto_returns hypertable
CREATE TABLE IF NOT EXISTS analytics.crypto_returns (
    id BIGSERIAL,
    time TIMESTAMPTZ NOT NULL,
    symbol VARCHAR(20) NOT NULL,
    exchange VARCHAR(20) NOT NULL,
    anchor_point_id UUID NOT NULL REFERENCES analytics.anchor_points(id) ON DELETE CASCADE,
    return_percent DECIMAL(10,4) NOT NULL,
    current_price DECIMAL(18,8) NOT NULL,
    anchor_price DECIMAL(18,8) NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (id, time)
);

-- Convert to hypertable (1-day chunks for returns data)
SELECT create_hypertable(
    'analytics.crypto_returns',
    'time',
    chunk_time_interval => INTERVAL '1 day',
    if_not_exists => TRUE
);

-- Create indexes for faster queries
CREATE INDEX IF NOT EXISTS idx_crypto_returns_symbol_anchor_time
    ON analytics.crypto_returns (symbol, anchor_point_id, time DESC);

CREATE INDEX IF NOT EXISTS idx_crypto_returns_anchor_time
    ON analytics.crypto_returns (anchor_point_id, time DESC);

CREATE INDEX IF NOT EXISTS idx_crypto_returns_time
    ON analytics.crypto_returns (time DESC);

-- Add retention policy: keep returns for 90 days
SELECT add_retention_policy(
    'analytics.crypto_returns',
    INTERVAL '90 days',
    if_not_exists => TRUE
);

-- Add compression policy: compress chunks older than 7 days
SELECT add_compression_policy(
    'analytics.crypto_returns',
    INTERVAL '7 days',
    if_not_exists => TRUE
);

-- Create materialized view for latest returns per symbol
CREATE MATERIALIZED VIEW IF NOT EXISTS analytics.latest_returns AS
SELECT DISTINCT ON (symbol, anchor_point_id)
    symbol,
    anchor_point_id,
    time,
    return_percent,
    current_price,
    anchor_price
FROM analytics.crypto_returns
ORDER BY symbol, anchor_point_id, time DESC;

CREATE INDEX IF NOT EXISTS idx_latest_returns_anchor
    ON analytics.latest_returns (anchor_point_id);

COMMENT ON TABLE analytics.anchor_points IS 'Time anchor points for calculating cryptocurrency returns';
COMMENT ON TABLE analytics.crypto_returns IS 'Time-series data of cryptocurrency returns from anchor points';
COMMENT ON MATERIALIZED VIEW analytics.latest_returns IS 'Latest return values for each symbol and anchor point';
