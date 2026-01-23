/**
 * Spaghetti chart data models for cryptocurrency return visualization
 */

export interface AnchorPoint {
  id: string;
  name: string;
  anchorTime: string;
  description?: string;
  createdAt: string;
  updatedAt?: string;
}

export interface ReturnDataPoint {
  time: string;
  returnPercent: number;
}

export interface CryptoReturnLine {
  symbol: string;
  exchange: string;
  currentReturn: number;
  dataPoints: ReturnDataPoint[];
}

export interface SpaghettiChartData {
  anchorPointId: string;
  anchorPointName: string;
  anchorTime: string;
  lines: CryptoReturnLine[];
}

export interface CreateAnchorPointRequest {
  name: string;
  anchorTime: Date;
  description?: string;
}

export interface UpdateAnchorPointRequest {
  name: string;
  anchorTime: Date;
  description?: string;
}

export interface AnchorPointsResponse {
  anchorPoints: AnchorPoint[];
}

export interface SpaghettiChartOptions {
  anchorPointId?: string;
  topN?: number;
}

export interface ChartLine {
  name: string;
  data: [number, number][]; // [timestamp, return percentage]
  color?: string;
  lineWidth?: number;
  marker?: {
    enabled: boolean;
    radius?: number;
  };
}
