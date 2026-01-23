import { Injectable } from '@angular/core';
import { Observable, Subject, BehaviorSubject, firstValueFrom } from 'rxjs';
import { ApiService } from '../../../core/services/api.service';
import { SignalRService } from '../../../core/services/signalr.service';
import {
  OrderBook,
  OrderBookSnapshot,
  OrderBookUpdateEvent,
  OrderBookOptions,
  HeatmapData,
  HeatmapDataPoint,
  HeatmapResponse
} from '../models/orderbook.models';

/**
 * Service for managing order book data and real-time updates
 */
@Injectable({
  providedIn: 'root'
})
export class OrderBookDataService {
  private orderBookUpdates$ = new Subject<OrderBookUpdateEvent>();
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
      await this.signalRService.connect('orderbook');
      this.isHubConnected$.next(true);

      // Register handler for order book updates
      this.signalRService.on('orderbook', 'ReceiveOrderBookUpdate', (update: OrderBookUpdateEvent) => {
        console.log('Received order book update:', update);
        this.orderBookUpdates$.next(update);
      });

      console.log('OrderBook hub connected successfully');
    } catch (error) {
      console.error('Failed to connect to order book hub:', error);
      this.isHubConnected$.next(false);
    }
  }

  /**
   * Get current order book snapshot
   */
  async getCurrentOrderBook(symbol: string, exchange: string): Promise<OrderBook | null> {
    try {
      const response = await firstValueFrom(
        this.apiService.getCurrentOrderBook(symbol, exchange)
      );
      return response;
    } catch (error) {
      console.error('Failed to fetch current order book:', error);
      return null;
    }
  }

  /**
   * Get heatmap data for visualization
   */
  async getHeatmapData(options: OrderBookOptions): Promise<HeatmapData | null> {
    const { symbol, exchange, sampleCount = 100, timeRange = 60 } = options;

    try {
      const to = new Date();
      const from = new Date(to.getTime() - timeRange * 60 * 1000);

      const response: HeatmapResponse = await firstValueFrom(
        this.apiService.getOrderBookHeatmap(symbol, exchange, from, to, sampleCount)
      );

      return this.transformHeatmapResponse(response);
    } catch (error) {
      console.error('Failed to fetch heatmap data:', error);
      return null;
    }
  }

  /**
   * Subscribe to real-time order book updates
   */
  async subscribeToOrderBook(exchange: string, symbol: string): Promise<void> {
    const key = this.getSubscriptionKey(exchange, symbol);

    if (this.currentSubscriptions.has(key)) {
      console.log(`Already subscribed to order book: ${key}`);
      return;
    }

    try {
      // Ensure hub is connected
      if (!this.isHubConnected$.value) {
        await this.initializeSignalR();
      }

      // Subscribe to order book updates
      await this.signalRService.invoke(
        'orderbook',
        'SubscribeToOrderBook',
        exchange,
        symbol
      );

      this.currentSubscriptions.set(key, true);
      console.log(`Subscribed to order book: ${key}`);
    } catch (error) {
      console.error(`Failed to subscribe to order book ${key}:`, error);
    }
  }

  /**
   * Unsubscribe from real-time order book updates
   */
  async unsubscribeFromOrderBook(exchange: string, symbol: string): Promise<void> {
    const key = this.getSubscriptionKey(exchange, symbol);

    if (!this.currentSubscriptions.has(key)) {
      return;
    }

    try {
      await this.signalRService.invoke(
        'orderbook',
        'UnsubscribeFromOrderBook',
        exchange,
        symbol
      );

      this.currentSubscriptions.delete(key);
      console.log(`Unsubscribed from order book: ${key}`);
    } catch (error) {
      console.error(`Failed to unsubscribe from order book ${key}:`, error);
    }
  }

  /**
   * Get observable for order book updates
   */
  getOrderBookUpdates(): Observable<OrderBookUpdateEvent> {
    return this.orderBookUpdates$.asObservable();
  }

  /**
   * Transform API heatmap response to chart data
   */
  private transformHeatmapResponse(response: HeatmapResponse): HeatmapData {
    const bidData: HeatmapDataPoint[] = [];
    const askData: HeatmapDataPoint[] = [];

    let minPrice = Infinity;
    let maxPrice = -Infinity;
    let minTime = Infinity;
    let maxTime = -Infinity;

    response.samples.forEach(sample => {
      const timestamp = new Date(sample.time).getTime();
      const dataPoint: HeatmapDataPoint = {
        time: timestamp,
        price: sample.price,
        volume: sample.cumulativeQuantity,
        side: sample.side
      };

      if (sample.side === 'bid') {
        bidData.push(dataPoint);
      } else {
        askData.push(dataPoint);
      }

      // Update bounds
      minPrice = Math.min(minPrice, sample.price);
      maxPrice = Math.max(maxPrice, sample.price);
      minTime = Math.min(minTime, timestamp);
      maxTime = Math.max(maxTime, timestamp);
    });

    return {
      symbol: response.symbol,
      exchange: response.exchange,
      bidData,
      askData,
      minPrice,
      maxPrice,
      minTime,
      maxTime
    };
  }

  /**
   * Get subscription key
   */
  private getSubscriptionKey(exchange: string, symbol: string): string {
    return `${exchange}:${symbol}`.toLowerCase();
  }

  /**
   * Cleanup all subscriptions
   */
  async cleanup(): Promise<void> {
    const unsubscribePromises = Array.from(this.currentSubscriptions.keys()).map(key => {
      const [exchange, symbol] = key.split(':');
      return this.unsubscribeFromOrderBook(exchange, symbol);
    });

    await Promise.all(unsubscribePromises);
    this.currentSubscriptions.clear();
  }
}
