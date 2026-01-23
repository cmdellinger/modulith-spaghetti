import { Injectable } from '@angular/core';
import { Observable, Subject, BehaviorSubject, firstValueFrom } from 'rxjs';
import { ApiService } from '../../../core/services/api.service';
import { SignalRService } from '../../../core/services/signalr.service';
import {
  ChartCandle,
  CandleData,
  CandleUpdateEvent,
  ChartOptions,
  Timeframe
} from '../models/chart.models';

/**
 * Service for managing chart data and real-time updates
 */
@Injectable({
  providedIn: 'root'
})
export class ChartDataService {
  private candleUpdates$ = new Subject<CandleUpdateEvent>();
  private currentSubscriptions = new Map<string, boolean>();
  private isHubConnected$ = new BehaviorSubject<boolean>(false);

  constructor(
    private apiService: ApiService,
    private signalRService: SignalRService
  ) {
    this.initializeSignalR();
  }

  /**
   * Initialize SignalR connection and register event handlers
   */
  private async initializeSignalR(): Promise<void> {
    try {
      await this.signalRService.connect('charts');
      this.isHubConnected$.next(true);

      // Register handler for candle updates
      this.signalRService.on('charts', 'ReceiveCandleUpdate', (update: CandleUpdateEvent) => {
        console.log('Received candle update:', update);
        this.candleUpdates$.next(update);
      });

      console.log('Chart hub connected successfully');
    } catch (error) {
      console.error('Failed to connect to chart hub:', error);
      this.isHubConnected$.next(false);
    }
  }

  /**
   * Get historical candle data
   */
  async getHistoricalCandles(options: ChartOptions): Promise<ChartCandle[]> {
    const { symbol, exchange, timeframe, candleCount = 200 } = options;

    const to = new Date();
    const from = this.calculateFromDate(to, timeframe, candleCount);

    try {
      const response = await firstValueFrom(
        this.apiService.getChartCandles(symbol, exchange, timeframe, from, to)
      );

      return this.mapCandleData(response.candles);
    } catch (error) {
      console.error('Failed to fetch historical candles:', error);
      return [];
    }
  }

  /**
   * Subscribe to real-time candle updates for a symbol
   */
  async subscribeToCandles(
    exchange: string,
    symbol: string,
    timeframe: Timeframe
  ): Promise<void> {
    const key = this.getSubscriptionKey(exchange, symbol, timeframe);

    if (this.currentSubscriptions.has(key)) {
      console.log(`Already subscribed to ${key}`);
      return;
    }

    try {
      // Ensure hub is connected
      if (!this.isHubConnected$.value) {
        await this.initializeSignalR();
      }

      // Subscribe to candle updates
      await this.signalRService.invoke(
        'charts',
        'SubscribeToCandles',
        exchange,
        symbol,
        timeframe
      );

      this.currentSubscriptions.set(key, true);
      console.log(`Subscribed to candles: ${key}`);
    } catch (error) {
      console.error(`Failed to subscribe to ${key}:`, error);
    }
  }

  /**
   * Unsubscribe from real-time candle updates
   */
  async unsubscribeFromCandles(
    exchange: string,
    symbol: string,
    timeframe: Timeframe
  ): Promise<void> {
    const key = this.getSubscriptionKey(exchange, symbol, timeframe);

    if (!this.currentSubscriptions.has(key)) {
      return;
    }

    try {
      await this.signalRService.invoke(
        'charts',
        'UnsubscribeFromCandles',
        exchange,
        symbol,
        timeframe
      );

      this.currentSubscriptions.delete(key);
      console.log(`Unsubscribed from candles: ${key}`);
    } catch (error) {
      console.error(`Failed to unsubscribe from ${key}:`, error);
    }
  }

  /**
   * Get observable for candle updates
   */
  getCandleUpdates(): Observable<CandleUpdateEvent> {
    return this.candleUpdates$.asObservable();
  }

  /**
   * Get available symbols
   */
  async getSymbols(): Promise<string[]> {
    try {
      return await firstValueFrom(this.apiService.getSymbols());
    } catch (error) {
      console.error('Failed to fetch symbols:', error);
      return [];
    }
  }

  /**
   * Get available timeframes
   */
  async getTimeframes(): Promise<string[]> {
    try {
      return await firstValueFrom(this.apiService.getTimeframes());
    } catch (error) {
      console.error('Failed to fetch timeframes:', error);
      return ['1m', '5m', '15m', '1h', '4h', '1d'];
    }
  }

  /**
   * Calculate from date based on timeframe and candle count
   */
  private calculateFromDate(to: Date, timeframe: Timeframe, candleCount: number): Date {
    const from = new Date(to);
    const minutes = this.timeframeToMinutes(timeframe) * candleCount;
    from.setMinutes(from.getMinutes() - minutes);
    return from;
  }

  /**
   * Convert timeframe to minutes
   */
  private timeframeToMinutes(timeframe: Timeframe): number {
    const mapping: Record<Timeframe, number> = {
      '1m': 1,
      '5m': 5,
      '15m': 15,
      '1h': 60,
      '4h': 240,
      '1d': 1440
    };
    return mapping[timeframe];
  }

  /**
   * Map API candle data to chart candles
   */
  private mapCandleData(candles: CandleData[]): ChartCandle[] {
    return candles.map(candle => ({
      time: new Date(candle.time),
      open: candle.open,
      high: candle.high,
      low: candle.low,
      close: candle.close,
      volume: candle.volume
    }));
  }

  /**
   * Get subscription key
   */
  private getSubscriptionKey(exchange: string, symbol: string, timeframe: string): string {
    return `${exchange}:${symbol}:${timeframe}`.toLowerCase();
  }

  /**
   * Cleanup all subscriptions
   */
  async cleanup(): Promise<void> {
    const unsubscribePromises = Array.from(this.currentSubscriptions.keys()).map(key => {
      const [exchange, symbol, timeframe] = key.split(':');
      return this.unsubscribeFromCandles(exchange, symbol, timeframe as Timeframe);
    });

    await Promise.all(unsubscribePromises);
    this.currentSubscriptions.clear();
  }
}
