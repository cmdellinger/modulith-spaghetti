import {
  Component,
  Input,
  OnInit,
  OnDestroy,
  ViewChild,
  ElementRef,
  AfterViewInit
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import * as Highcharts from 'highcharts';
import { Subject, takeUntil } from 'rxjs';
import { OrderBookDataService } from '../../services/orderbook-data.service';
import {
  HeatmapData,
  OrderBookUpdateEvent
} from '../../models/orderbook.models';

/**
 * Order book heatmap component showing liquidity depth over time
 */
@Component({
  selector: 'app-orderbook-heatmap',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './orderbook-heatmap.component.html',
  styleUrls: ['./orderbook-heatmap.component.scss']
})
export class OrderbookHeatmapComponent implements OnInit, AfterViewInit, OnDestroy {
  @ViewChild('chartContainer', { static: false }) chartContainer!: ElementRef;

  @Input() symbol: string = 'BTCUSDT';
  @Input() exchange: string = 'coinbase';
  @Input() sampleCount: number = 100;
  @Input() timeRange: number = 60; // in minutes

  Highcharts: typeof Highcharts = Highcharts;
  chart?: Highcharts.Chart;

  isLoading = false;
  errorMessage: string | null = null;
  lastUpdateTime: Date | null = null;
  currentBestBid: number | null = null;
  currentBestAsk: number | null = null;
  currentSpread: number | null = null;

  private destroy$ = new Subject<void>();
  private heatmapData: HeatmapData | null = null;

  constructor(private orderBookDataService: OrderBookDataService) {}

  async ngOnInit(): Promise<void> {
    // Subscribe to order book updates
    this.orderBookDataService
      .getOrderBookUpdates()
      .pipe(takeUntil(this.destroy$))
      .subscribe(update => this.handleOrderBookUpdate(update));
  }

  async ngAfterViewInit(): Promise<void> {
    await this.loadHeatmap();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();

    if (this.chart) {
      this.chart.destroy();
    }

    // Unsubscribe from real-time updates
    this.orderBookDataService.unsubscribeFromOrderBook(this.exchange, this.symbol);
  }

  /**
   * Load heatmap with historical data
   */
  async loadHeatmap(): Promise<void> {
    this.isLoading = true;
    this.errorMessage = null;

    try {
      // Fetch heatmap data
      const data = await this.orderBookDataService.getHeatmapData({
        symbol: this.symbol,
        exchange: this.exchange,
        sampleCount: this.sampleCount,
        timeRange: this.timeRange
      });

      if (!data || (data.bidData.length === 0 && data.askData.length === 0)) {
        this.errorMessage = 'No order book data available for this symbol';
        this.isLoading = false;
        return;
      }

      this.heatmapData = data;

      // Create heatmap chart
      this.createHeatmap();

      // Subscribe to real-time updates
      await this.orderBookDataService.subscribeToOrderBook(this.exchange, this.symbol);

      // Get current order book for best bid/ask display
      const currentOrderBook = await this.orderBookDataService.getCurrentOrderBook(
        this.symbol,
        this.exchange
      );

      if (currentOrderBook) {
        this.currentBestBid = currentOrderBook.bestBid || null;
        this.currentBestAsk = currentOrderBook.bestAsk || null;
        this.currentSpread = currentOrderBook.spread || null;
      }

      this.isLoading = false;
    } catch (error) {
      console.error('Error loading heatmap:', error);
      this.errorMessage = 'Failed to load order book heatmap';
      this.isLoading = false;
    }
  }

  /**
   * Create Highcharts heatmap
   */
  private createHeatmap(): void {
    if (!this.chartContainer || !this.heatmapData) {
      return;
    }

    const { bidData, askData, minPrice, maxPrice } = this.heatmapData;

    // Transform data for Highcharts heatmap
    const bidHeatmapData = bidData.map(point => [
      point.time,
      point.price,
      point.volume
    ]);

    const askHeatmapData = askData.map(point => [
      point.time,
      point.price,
      point.volume
    ]);

    this.chart = Highcharts.chart(this.chartContainer.nativeElement, {
      chart: {
        type: 'heatmap',
        height: 600,
        backgroundColor: '#ffffff'
      },

      title: {
        text: `${this.symbol} Order Book Heatmap`,
        style: {
          fontSize: '18px',
          fontWeight: 'bold'
        }
      },

      subtitle: {
        text: `Exchange: ${this.exchange.toUpperCase()} | Time Range: ${this.timeRange} minutes`,
        style: {
          fontSize: '12px',
          color: '#666'
        }
      },

      xAxis: {
        type: 'datetime',
        title: {
          text: 'Time'
        },
        labels: {
          formatter: function() {
            return Highcharts.dateFormat('%H:%M', this.value as number);
          }
        }
      },

      yAxis: {
        title: {
          text: 'Price'
        },
        min: minPrice,
        max: maxPrice,
        gridLineWidth: 0
      },

      colorAxis: {
        min: 0,
        minColor: '#FFFFFF',
        maxColor: '#26a69a',
        stops: [
          [0, '#FFFFFF'],
          [0.2, '#B2DFDB'],
          [0.4, '#80CBC4'],
          [0.6, '#4DB6AC'],
          [0.8, '#26A69A'],
          [1, '#00897B']
        ]
      },

      legend: {
        align: 'right',
        layout: 'vertical',
        margin: 0,
        verticalAlign: 'top',
        y: 25,
        symbolHeight: 280
      },

      tooltip: {
        formatter: function(this: any) {
          return `<b>Time:</b> ${Highcharts.dateFormat('%H:%M:%S', this.x)}<br/>` +
                 `<b>Price:</b> $${this.y.toFixed(2)}<br/>` +
                 `<b>Volume:</b> ${this.point?.value?.toFixed(4) || 0}`;
        }
      },

      series: [{
        name: 'Bids',
        type: 'heatmap',
        data: bidHeatmapData as any,
        borderWidth: 0,
        nullColor: '#EFEFEF',
        colsize: 60 * 1000, // 1 minute in milliseconds
        turboThreshold: 0
      }, {
        name: 'Asks',
        type: 'heatmap',
        data: askHeatmapData as any,
        borderWidth: 0,
        nullColor: '#EFEFEF',
        colsize: 60 * 1000,
        turboThreshold: 0
      }] as any,

      credits: {
        enabled: false
      },

      responsive: {
        rules: [{
          condition: {
            maxWidth: 800
          },
          chartOptions: {
            legend: {
              align: 'center',
              verticalAlign: 'bottom',
              layout: 'horizontal'
            }
          }
        }]
      }
    });
  }

  /**
   * Handle real-time order book update
   */
  private handleOrderBookUpdate(update: OrderBookUpdateEvent): void {
    // Check if update is for this heatmap
    if (update.symbol !== this.symbol || update.exchange !== this.exchange) {
      return;
    }

    // Update best bid/ask display
    this.currentBestBid = update.orderBook.bestBid || null;
    this.currentBestAsk = update.orderBook.bestAsk || null;
    this.currentSpread = update.orderBook.spread || null;
    this.lastUpdateTime = new Date();

    console.log('Order book updated:', {
      bestBid: this.currentBestBid,
      bestAsk: this.currentBestAsk,
      spread: this.currentSpread
    });
  }

  /**
   * Refresh heatmap data
   */
  async refresh(): Promise<void> {
    if (this.chart) {
      this.chart.destroy();
    }
    await this.loadHeatmap();
  }

  /**
   * Format number with decimals
   */
  formatNumber(value: number | null, decimals: number = 2): string {
    return value !== null ? value.toFixed(decimals) : 'N/A';
  }
}
