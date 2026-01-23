/**
 * Chart data models for candlestick charts
 */

export interface CandleData {
  time: string;
  open: number;
  high: number;
  low: number;
  close: number;
  volume: number;
}

export interface ChartCandle {
  time: Date;
  open: number;
  high: number;
  low: number;
  close: number;
  volume: number;
}

export interface ChartDataResponse {
  symbol: string;
  exchange: string;
  timeframe: string;
  candles: CandleData[];
}

export interface CandleUpdateEvent {
  symbol: string;
  exchange: string;
  timeframe: string;
  candle: CandleData;
}

export type Timeframe = '1m' | '5m' | '15m' | '1h' | '4h' | '1d';

export interface ChartOptions {
  symbol: string;
  exchange: string;
  timeframe: Timeframe;
  candleCount?: number;
}

export const AVAILABLE_TIMEFRAMES: Timeframe[] = ['1m', '5m', '15m', '1h', '4h', '1d'];

export const TIMEFRAME_LABELS: Record<Timeframe, string> = {
  '1m': '1 Minute',
  '5m': '5 Minutes',
  '15m': '15 Minutes',
  '1h': '1 Hour',
  '4h': '4 Hours',
  '1d': '1 Day'
};
