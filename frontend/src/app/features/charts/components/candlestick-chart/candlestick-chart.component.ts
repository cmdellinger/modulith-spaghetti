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
import * as Highcharts from 'highcharts/highstock';
import { Subject, takeUntil } from 'rxjs';
import { ChartDataService } from '../../services/chart-data.service';
import {
  ChartCandle,
  CandleUpdateEvent,
  Timeframe,
  AVAILABLE_TIMEFRAMES,
  TIMEFRAME_LABELS
} from '../../models/chart.models';

/**
 * Candlestick chart component using Highcharts Stock
 */
@Component({
  selector: 'app-candlestick-chart',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './candlestick-chart.component.html',
  styleUrls: ['./candlestick-chart.component.scss']
})
export class CandlestickChartComponent implements OnInit, AfterViewInit, OnDestroy {
  @ViewChild('chartContainer', { static: false }) chartContainer!: ElementRef;

  @Input() symbol: string = 'BTCUSDT';
  @Input() exchange: string = 'coinbase';
  @Input() initialTimeframe: Timeframe = '1h';
  @Input() candleCount: number = 200;

  Highcharts: typeof Highcharts = Highcharts;
  chart?: Highcharts.Chart;

  currentTimeframe: Timeframe = '1h';
  availableTimeframes = AVAILABLE_TIMEFRAMES;
  timeframeLabels = TIMEFRAME_LABELS;

  isLoading = false;
  errorMessage: string | null = null;
  lastUpdateTime: Date | null = null;

  private destroy$ = new Subject<void>();
  private candleData: ChartCandle[] = [];

  constructor(private chartDataService: ChartDataService) {}

  async ngOnInit(): Promise<void> {
    this.currentTimeframe = this.initialTimeframe;

    // Subscribe to candle updates
    this.chartDataService
      .getCandleUpdates()
      .pipe(takeUntil(this.destroy$))
      .subscribe(update => this.handleCandleUpdate(update));
  }

  async ngAfterViewInit(): Promise<void> {
    await this.loadChart();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();

    if (this.chart) {
      this.chart.destroy();
    }

    // Unsubscribe from real-time updates
    this.chartDataService.unsubscribeFromCandles(
      this.exchange,
      this.symbol,
      this.currentTimeframe
    );
  }

  /**
   * Load chart with historical data
   */
  async loadChart(): Promise<void> {
    this.isLoading = true;
    this.errorMessage = null;

    try {
      // Fetch historical data
      const candles = await this.chartDataService.getHistoricalCandles({
        symbol: this.symbol,
        exchange: this.exchange,
        timeframe: this.currentTimeframe,
        candleCount: this.candleCount
      });

      if (candles.length === 0) {
        this.errorMessage = 'No data available for this symbol and timeframe';
        this.isLoading = false;
        return;
      }

      this.candleData = candles;

      // Create chart
      this.createChart();

      // Subscribe to real-time updates
      await this.chartDataService.subscribeToCandles(
        this.exchange,
        this.symbol,
        this.currentTimeframe
      );

      this.isLoading = false;
    } catch (error) {
      console.error('Error loading chart:', error);
      this.errorMessage = 'Failed to load chart data';
      this.isLoading = false;
    }
  }

  /**
   * Create Highcharts candlestick chart
   */
  private createChart(): void {
    if (!this.chartContainer) {
      return;
    }

    const ohlcData = this.candleData.map(candle => [
      candle.time.getTime(),
      candle.open,
      candle.high,
      candle.low,
      candle.close
    ]);

    const volumeData = this.candleData.map(candle => [
      candle.time.getTime(),
      candle.volume
    ]);

    this.chart = Highcharts.stockChart(this.chartContainer.nativeElement, {
      chart: {
        height: 600,
        backgroundColor: '#ffffff'
      },

      rangeSelector: {
        enabled: false
      },

      navigator: {
        enabled: true,
        height: 40
      },

      scrollbar: {
        enabled: true
      },

      title: {
        text: `${this.symbol} - ${this.timeframeLabels[this.currentTimeframe]}`,
        style: {
          fontSize: '18px',
          fontWeight: 'bold'
        }
      },

      subtitle: {
        text: `Exchange: ${this.exchange.toUpperCase()}`,
        style: {
          fontSize: '12px',
          color: '#666'
        }
      },

      xAxis: {
        type: 'datetime',
        labels: {
          formatter: function() {
            return Highcharts.dateFormat('%H:%M', this.value as number);
          }
        }
      },

      yAxis: [{
        labels: {
          align: 'right',
          x: -3
        },
        title: {
          text: 'Price'
        },
        height: '70%',
        lineWidth: 2,
        resize: {
          enabled: true
        }
      }, {
        labels: {
          align: 'right',
          x: -3
        },
        title: {
          text: 'Volume'
        },
        top: '75%',
        height: '25%',
        offset: 0,
        lineWidth: 2
      }],

      tooltip: {
        split: true,
        shared: false
      },

      plotOptions: {
        candlestick: {
          color: '#ef5350',
          upColor: '#26a69a',
          lineColor: '#ef5350',
          upLineColor: '#26a69a'
        },
        column: {
          color: '#7cb5ec'
        }
      },

      series: [{
        type: 'candlestick',
        name: this.symbol,
        data: ohlcData,
        id: 'candlestick',
        tooltip: {
          valueDecimals: 2
        }
      }, {
        type: 'column',
        name: 'Volume',
        data: volumeData,
        yAxis: 1,
        id: 'volume'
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
            rangeSelector: {
              enabled: false
            }
          }
        }]
      }
    });
  }

  /**
   * Handle real-time candle update
   */
  private handleCandleUpdate(update: CandleUpdateEvent): void {
    // Check if update is for this chart
    if (
      update.symbol !== this.symbol ||
      update.exchange !== this.exchange ||
      update.timeframe !== this.currentTimeframe
    ) {
      return;
    }

    if (!this.chart) {
      return;
    }

    const candleSeries = this.chart.get('candlestick') as Highcharts.Series;
    const volumeSeries = this.chart.get('volume') as Highcharts.Series;

    if (!candleSeries || !volumeSeries) {
      return;
    }

    const timestamp = new Date(update.candle.time).getTime();
    const ohlcPoint = [
      timestamp,
      update.candle.open,
      update.candle.high,
      update.candle.low,
      update.candle.close
    ];
    const volumePoint = [timestamp, update.candle.volume];

    // Check if this is an update to the last candle or a new candle
    const lastCandleIndex = candleSeries.data.length - 1;
    const lastCandle = candleSeries.data[lastCandleIndex];

    if (lastCandle && lastCandle.x === timestamp) {
      // Update existing candle
      lastCandle.update(ohlcPoint as any, false);
      volumeSeries.data[lastCandleIndex].update(volumePoint as any, false);
    } else {
      // Add new candle
      candleSeries.addPoint(ohlcPoint as any, false, candleSeries.data.length >= this.candleCount);
      volumeSeries.addPoint(volumePoint as any, false, volumeSeries.data.length >= this.candleCount);
    }

    this.chart.redraw();
    this.lastUpdateTime = new Date();
  }

  /**
   * Change timeframe
   */
  async onTimeframeChange(newTimeframe: Timeframe): Promise<void> {
    if (newTimeframe === this.currentTimeframe) {
      return;
    }

    // Unsubscribe from current timeframe
    await this.chartDataService.unsubscribeFromCandles(
      this.exchange,
      this.symbol,
      this.currentTimeframe
    );

    // Update timeframe
    this.currentTimeframe = newTimeframe;

    // Reload chart with new timeframe
    if (this.chart) {
      this.chart.destroy();
    }

    await this.loadChart();
  }

  /**
   * Refresh chart data
   */
  async refresh(): Promise<void> {
    if (this.chart) {
      this.chart.destroy();
    }
    await this.loadChart();
  }
}
