/**
 * Dashboard Models
 * Defines types for panel configuration and layout management
 */

import { Timeframe } from '../../charts/models/chart.models';

/**
 * Available panel types
 */
export enum PanelType {
  Candlestick = 'candlestick',
  Heatmap = 'heatmap',
  Spaghetti = 'spaghetti'
}

/**
 * Panel configuration
 */
export interface PanelConfig {
  id: string;
  type: PanelType;
  title: string;
  width: number;
  height: number;
  x: number;
  y: number;
  zIndex: number;

  // Panel-specific configuration
  config?: CandlestickConfig | HeatmapConfig | SpaghettiConfig;
}

/**
 * Candlestick chart configuration
 */
export interface CandlestickConfig {
  symbol: string;
  exchange: string;
  timeframe: Timeframe;
  candleCount: number;
}

/**
 * Heatmap configuration
 */
export interface HeatmapConfig {
  symbol: string;
  exchange: string;
  sampleCount: number;
  timeRange: number;
}

/**
 * Spaghetti chart configuration
 */
export interface SpaghettiConfig {
  topN: number;
  selectedAnchorPointId?: string;
}

/**
 * Dashboard layout state
 */
export interface DashboardLayout {
  panels: PanelConfig[];
  lastUpdated: Date;
}

/**
 * Panel template for creating new panels
 */
export interface PanelTemplate {
  type: PanelType;
  title: string;
  defaultWidth: number;
  defaultHeight: number;
  defaultConfig: CandlestickConfig | HeatmapConfig | SpaghettiConfig;
}

/**
 * Default panel templates
 */
export const DEFAULT_PANEL_TEMPLATES: Record<PanelType, PanelTemplate> = {
  [PanelType.Candlestick]: {
    type: PanelType.Candlestick,
    title: 'BTC/USDT Chart',
    defaultWidth: 900,
    defaultHeight: 700,
    defaultConfig: {
      symbol: 'BTCUSDT',
      exchange: 'coinbase',
      timeframe: '1h',
      candleCount: 200
    } as CandlestickConfig
  },
  [PanelType.Heatmap]: {
    type: PanelType.Heatmap,
    title: 'BTC/USDT Order Book Heatmap',
    defaultWidth: 900,
    defaultHeight: 700,
    defaultConfig: {
      symbol: 'BTCUSDT',
      exchange: 'coinbase',
      sampleCount: 100,
      timeRange: 60
    } as HeatmapConfig
  },
  [PanelType.Spaghetti]: {
    type: PanelType.Spaghetti,
    title: 'Cryptocurrency Returns - Spaghetti Chart',
    defaultWidth: 1100,
    defaultHeight: 850,
    defaultConfig: {
      topN: 200
    } as SpaghettiConfig
  }
};
