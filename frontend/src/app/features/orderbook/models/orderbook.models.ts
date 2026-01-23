/**
 * Order book data models for heatmap visualization
 */

export interface OrderBookLevel {
  price: number;
  quantity: number;
}

export interface OrderBook {
  time: string;
  symbol: string;
  exchange: string;
  bids: OrderBookLevel[];
  asks: OrderBookLevel[];
  bestBid?: number;
  bestAsk?: number;
  spread?: number;
  midPrice?: number;
}

export interface OrderBookSnapshot {
  time: Date;
  symbol: string;
  exchange: string;
  bids: OrderBookLevel[];
  asks: OrderBookLevel[];
}

export interface HeatmapDataPoint {
  time: number; // timestamp in milliseconds
  price: number;
  volume: number;
  side: 'bid' | 'ask';
}

export interface HeatmapData {
  symbol: string;
  exchange: string;
  bidData: HeatmapDataPoint[];
  askData: HeatmapDataPoint[];
  minPrice: number;
  maxPrice: number;
  minTime: number;
  maxTime: number;
}

export interface OrderBookUpdateEvent {
  symbol: string;
  exchange: string;
  orderBook: OrderBook;
}

export interface OrderBookOptions {
  symbol: string;
  exchange: string;
  sampleCount?: number;
  timeRange?: number; // in minutes
}

export interface HeatmapSample {
  time: string;
  price: number;
  cumulativeQuantity: number;
  side: 'bid' | 'ask';
}

export interface HeatmapResponse {
  symbol: string;
  exchange: string;
  samples: HeatmapSample[];
  startTime: string;
  endTime: string;
}
