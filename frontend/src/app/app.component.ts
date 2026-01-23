import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterOutlet } from '@angular/router';
import { SignalRService, ConnectionState } from './core/services/signalr.service';
import { ApiService } from './core/services/api.service';
import { MainDashboardComponent } from './features/dashboard/components/main-dashboard/main-dashboard.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, RouterOutlet, MainDashboardComponent],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss'
})
export class AppComponent implements OnInit, OnDestroy {
  constructor(
    private signalRService: SignalRService,
    private apiService: ApiService
  ) {}

  async ngOnInit(): Promise<void> {
    // Initialize SignalR connections
    await this.initializeConnections();
  }

  async ngOnDestroy(): Promise<void> {
    await this.signalRService.disconnectAll();
  }

  private async initializeConnections(): Promise<void> {
    try {
      // Connect to market data hub
      await this.signalRService.connect('marketdata');
      console.log('Market data hub connected');

      // Connect to charts hub
      await this.signalRService.connect('charts');
      console.log('Charts hub connected');

      // Connect to order book hub
      await this.signalRService.connect('orderbook');
      console.log('Order book hub connected');
    } catch (error) {
      console.error('Failed to initialize SignalR connections:', error);
    }
  }
}
