import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterOutlet } from '@angular/router';
import { SignalRService, ConnectionState } from './core/services/signalr.service';
import { ApiService } from './core/services/api.service';
import { ResizablePanelComponent } from './shared/components/resizable-panel/resizable-panel.component';
import { CandlestickChartComponent } from './features/charts/components/candlestick-chart/candlestick-chart.component';
import { OrderbookHeatmapComponent } from './features/orderbook/components/orderbook-heatmap/orderbook-heatmap.component';
import { SpaghettiChartComponent } from './features/spaghetti/components/spaghetti-chart/spaghetti-chart.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, RouterOutlet, ResizablePanelComponent, CandlestickChartComponent, OrderbookHeatmapComponent, SpaghettiChartComponent],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss'
})
export class AppComponent implements OnInit, OnDestroy {
  title = 'FinChart';
  marketDataState$ = this.signalRService.getConnectionState('marketdata');
  symbols: string[] = [];
  connectionMessage: string = 'Connecting to SignalR...';
  showPanel = true;
  showChart = true;
  showHeatmap = true;
  showSpaghetti = true;

  constructor(
    private signalRService: SignalRService,
    private apiService: ApiService
  ) {}

  async ngOnInit(): Promise<void> {
    // Test SignalR connection
    await this.testSignalRConnection();

    // Test API service
    await this.testApiService();
  }

  async ngOnDestroy(): Promise<void> {
    await this.signalRService.disconnectAll();
  }

  private async testSignalRConnection(): Promise<void> {
    try {
      // Connect to market data hub
      await this.signalRService.connect('marketdata');
      this.connectionMessage = 'Connected to SignalR successfully!';

      // Listen for candle updates
      this.signalRService.on('marketdata', 'ReceiveCandleUpdate', (candle: any) => {
        console.log('Received candle update:', candle);
      });

      console.log('SignalR connection test completed');
    } catch (error) {
      console.error('SignalR connection failed:', error);
      this.connectionMessage = 'Failed to connect to SignalR';
    }
  }

  private async testApiService(): Promise<void> {
    try {
      // Test getting symbols
      this.apiService.getSymbols().subscribe({
        next: (symbols) => {
          this.symbols = symbols;
          console.log('Available symbols:', symbols);
        },
        error: (error) => {
          console.error('Failed to fetch symbols:', error);
        }
      });
    } catch (error) {
      console.error('API service test failed:', error);
    }
  }

  onClosePanel(): void {
    this.showPanel = false;
  }

  onCloseChart(): void {
    this.showChart = false;
  }

  onCloseHeatmap(): void {
    this.showHeatmap = false;
  }

  onCloseSpaghetti(): void {
    this.showSpaghetti = false;
  }

  getConnectionStateClass(state: ConnectionState): string {
    switch (state) {
      case ConnectionState.Connected:
        return 'connected';
      case ConnectionState.Connecting:
      case ConnectionState.Reconnecting:
        return 'connecting';
      case ConnectionState.Disconnected:
        return 'disconnected';
      default:
        return '';
    }
  }

  getConnectionStateText(state: ConnectionState): string {
    switch (state) {
      case ConnectionState.Connected:
        return 'Connected';
      case ConnectionState.Connecting:
        return 'Connecting...';
      case ConnectionState.Reconnecting:
        return 'Reconnecting...';
      case ConnectionState.Disconnected:
        return 'Disconnected';
      default:
        return 'Unknown';
    }
  }
}
