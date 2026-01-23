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
import * as Highcharts from 'highcharts/highstock';
import { Subject, takeUntil } from 'rxjs';
import { SpaghettiDataService } from '../../services/spaghetti-data.service';
import { AnchorPointControlsComponent } from '../anchor-point-controls/anchor-point-controls.component';
import {
  SpaghettiChartData,
  ChartLine
} from '../../models/spaghetti.models';

/**
 * Spaghetti chart component showing returns of multiple cryptocurrencies from an anchor point
 */
@Component({
  selector: 'app-spaghetti-chart',
  standalone: true,
  imports: [CommonModule, AnchorPointControlsComponent],
  templateUrl: './spaghetti-chart.component.html',
  styleUrls: ['./spaghetti-chart.component.scss']
})
export class SpaghettiChartComponent implements OnInit, AfterViewInit, OnDestroy {
  @ViewChild('chartContainer', { static: false }) chartContainer!: ElementRef;

  @Input() topN: number = 200;

  Highcharts: typeof Highcharts = Highcharts;
  chart?: Highcharts.Chart;

  selectedAnchorPointId?: string;
  isLoading = false;
  errorMessage: string | null = null;

  private destroy$ = new Subject<void>();
  private chartData: SpaghettiChartData | null = null;

  constructor(private spaghettiDataService: SpaghettiDataService) {}

  async ngOnInit(): Promise<void> {}

  async ngAfterViewInit(): Promise<void> {}

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();

    if (this.chart) {
      this.chart.destroy();
    }
  }

  /**
   * Handle anchor point change
   */
  async onAnchorPointChanged(anchorPointId: string): Promise<void> {
    this.selectedAnchorPointId = anchorPointId;
    await this.loadChart();
  }

  /**
   * Handle anchor points update
   */
  async onAnchorPointsUpdated(): Promise<void> {
    // Reload chart with current anchor point
    if (this.selectedAnchorPointId) {
      await this.loadChart();
    }
  }

  /**
   * Load spaghetti chart data
   */
  async loadChart(): Promise<void> {
    if (!this.selectedAnchorPointId) {
      return;
    }

    this.isLoading = true;
    this.errorMessage = null;

    try {
      const data = await this.spaghettiDataService.getSpaghettiChartData({
        anchorPointId: this.selectedAnchorPointId,
        topN: this.topN
      });

      if (!data || data.lines.length === 0) {
        this.errorMessage = 'No data available for this anchor point';
        this.isLoading = false;
        return;
      }

      this.chartData = data;
      this.createChart();
      this.isLoading = false;
    } catch (error) {
      console.error('Error loading spaghetti chart:', error);
      this.errorMessage = 'Failed to load spaghetti chart';
      this.isLoading = false;
    }
  }

  /**
   * Create Highcharts spaghetti chart
   */
  private createChart(): void {
    if (!this.chartContainer || !this.chartData) {
      return;
    }

    const series = this.prepareChartSeries();
    const anchorTime = new Date(this.chartData.anchorTime).getTime();

    this.chart = Highcharts.stockChart(this.chartContainer.nativeElement, {
      chart: {
        height: 700,
        backgroundColor: '#ffffff',
        zooming: {
          type: 'x'
        }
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
        text: `Cryptocurrency Returns from ${this.chartData.anchorPointName}`,
        style: {
          fontSize: '18px',
          fontWeight: 'bold'
        }
      },

      subtitle: {
        text: `Showing top ${this.chartData.lines.length} cryptocurrencies`,
        style: {
          fontSize: '12px',
          color: '#666'
        }
      },

      xAxis: {
        type: 'datetime',
        plotLines: [{
          color: '#FF0000',
          width: 2,
          value: anchorTime,
          dashStyle: 'Dash',
          label: {
            text: 'Anchor Point',
            style: {
              color: '#FF0000',
              fontWeight: 'bold'
            }
          },
          zIndex: 5
        }]
      },

      yAxis: {
        title: {
          text: 'Return (%)'
        },
        labels: {
          formatter: function() {
            return this.value + '%';
          }
        },
        plotLines: [{
          value: 0,
          color: '#999',
          width: 1,
          dashStyle: 'Dash'
        }]
      },

      tooltip: {
        shared: false,
        formatter: function(this: any) {
          return `<b>${this.series.name}</b><br/>` +
                 `Time: ${Highcharts.dateFormat('%Y-%m-%d %H:%M', this.x)}<br/>` +
                 `Return: <b>${this.y.toFixed(2)}%</b>`;
        }
      },

      plotOptions: {
        line: {
          lineWidth: 1.5,
          states: {
            hover: {
              lineWidth: 3
            }
          },
          marker: {
            enabled: false,
            states: {
              hover: {
                enabled: true,
                radius: 4
              }
            }
          }
        }
      },

      series: series as any,

      legend: {
        enabled: false
      },

      credits: {
        enabled: false
      },

      responsive: {
        rules: [{
          condition: {
            maxWidth: 800
          },
          chartOptions: {
            chart: {
              height: 500
            }
          }
        }]
      }
    });
  }

  /**
   * Prepare chart series from data
   */
  private prepareChartSeries(): ChartLine[] {
    if (!this.chartData) {
      return [];
    }

    return this.chartData.lines.map((line, index) => {
      // Determine color based on current return
      let color: string;
      if (line.currentReturn > 50) {
        color = this.spaghettiDataService.getTopPerformerColor(index);
      } else if (line.currentReturn < -20) {
        color = this.spaghettiDataService.getBottomPerformerColor(index);
      } else {
        color = this.spaghettiDataService.generateLineColor(index, this.chartData!.lines.length);
      }

      // For now, we only have one data point per line (current return)
      // In a full implementation, dataPoints would have historical values
      const data: [number, number][] = line.dataPoints.map(point => [
        new Date(point.time).getTime(),
        point.returnPercent
      ]);

      return {
        name: `${line.symbol} (${line.currentReturn.toFixed(2)}%)`,
        data,
        color,
        lineWidth: line.currentReturn > 50 || line.currentReturn < -20 ? 2 : 1,
        marker: {
          enabled: false
        }
      };
    });
  }

  /**
   * Refresh chart
   */
  async refresh(): Promise<void> {
    if (this.chart) {
      this.chart.destroy();
    }
    await this.loadChart();
  }
}
