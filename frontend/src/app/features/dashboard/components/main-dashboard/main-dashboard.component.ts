import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { CdkDrag, CdkDragEnd } from '@angular/cdk/drag-drop';
import {
  PanelConfig,
  PanelType,
  DashboardLayout,
  DEFAULT_PANEL_TEMPLATES,
  CandlestickConfig,
  HeatmapConfig,
  SpaghettiConfig
} from '../../models/dashboard.models';
import { ResizablePanelComponent } from '../../../../shared/components/resizable-panel/resizable-panel.component';
import { CandlestickChartComponent } from '../../../charts/components/candlestick-chart/candlestick-chart.component';
import { OrderbookHeatmapComponent } from '../../../orderbook/components/orderbook-heatmap/orderbook-heatmap.component';
import { SpaghettiChartComponent } from '../../../spaghetti/components/spaghetti-chart/spaghetti-chart.component';

/**
 * Main dashboard component with draggable and resizable panels
 */
@Component({
  selector: 'app-main-dashboard',
  standalone: true,
  imports: [
    CommonModule,
    CdkDrag,
    ResizablePanelComponent,
    CandlestickChartComponent,
    OrderbookHeatmapComponent,
    SpaghettiChartComponent
  ],
  templateUrl: './main-dashboard.component.html',
  styleUrls: ['./main-dashboard.component.scss']
})
export class MainDashboardComponent implements OnInit, OnDestroy {
  private readonly STORAGE_KEY = 'finchart-dashboard-layout';
  private nextZIndex = 1000;

  panels: PanelConfig[] = [];
  PanelType = PanelType; // Make enum available to template
  showAddMenu = false;

  ngOnInit(): void {
    this.loadLayout();

    // If no panels exist, create default layout
    if (this.panels.length === 0) {
      this.createDefaultLayout();
    }
  }

  ngOnDestroy(): void {
    this.saveLayout();
  }

  /**
   * Create default dashboard layout
   */
  private createDefaultLayout(): void {
    // Add spaghetti chart at top
    this.addPanel(PanelType.Spaghetti, 50, 20);

    // Add candlestick chart below
    this.addPanel(PanelType.Candlestick, 50, 900);

    // Add heatmap to the right of candlestick
    this.addPanel(PanelType.Heatmap, 1000, 900);
  }

  /**
   * Add a new panel to the dashboard
   */
  addPanel(type: PanelType, x: number = 100, y: number = 100): void {
    const template = DEFAULT_PANEL_TEMPLATES[type];
    const id = this.generatePanelId();

    const panel: PanelConfig = {
      id,
      type,
      title: template.title,
      width: template.defaultWidth,
      height: template.defaultHeight,
      x,
      y,
      zIndex: this.nextZIndex++,
      config: { ...template.defaultConfig }
    };

    this.panels.push(panel);
    this.saveLayout();
    this.showAddMenu = false;
  }

  /**
   * Remove a panel from the dashboard
   */
  removePanel(panelId: string): void {
    const index = this.panels.findIndex(p => p.id === panelId);
    if (index !== -1) {
      this.panels.splice(index, 1);
      this.saveLayout();
    }
  }

  /**
   * Handle panel drag end
   */
  onPanelDragEnd(event: CdkDragEnd, panel: PanelConfig): void {
    const transform = event.source.element.nativeElement.style.transform;

    // Parse transform to get new position
    const match = transform.match(/translate3d\((-?\d+(?:\.\d+)?)px,\s*(-?\d+(?:\.\d+)?)px/);
    if (match) {
      panel.x += parseFloat(match[1]);
      panel.y += parseFloat(match[2]);

      // Reset transform after updating position
      event.source.element.nativeElement.style.transform = '';
    }

    this.saveLayout();
  }

  /**
   * Handle panel resize
   */
  onPanelResize(panel: PanelConfig, newWidth: number, newHeight: number): void {
    panel.width = newWidth;
    panel.height = newHeight;
    this.saveLayout();
  }

  /**
   * Bring panel to front when clicked
   */
  bringToFront(panel: PanelConfig): void {
    panel.zIndex = this.nextZIndex++;
    this.saveLayout();
  }

  /**
   * Toggle add panel menu
   */
  toggleAddMenu(): void {
    this.showAddMenu = !this.showAddMenu;
  }

  /**
   * Get available panel types for add menu
   */
  getAvailablePanelTypes(): Array<{ type: PanelType; label: string }> {
    return [
      { type: PanelType.Candlestick, label: 'Candlestick Chart' },
      { type: PanelType.Heatmap, label: 'Order Book Heatmap' },
      { type: PanelType.Spaghetti, label: 'Spaghetti Chart' }
    ];
  }

  /**
   * Save layout to localStorage
   */
  private saveLayout(): void {
    const layout: DashboardLayout = {
      panels: this.panels,
      lastUpdated: new Date()
    };

    try {
      localStorage.setItem(this.STORAGE_KEY, JSON.stringify(layout));
    } catch (error) {
      console.error('Failed to save dashboard layout:', error);
    }
  }

  /**
   * Load layout from localStorage
   */
  private loadLayout(): void {
    try {
      const stored = localStorage.getItem(this.STORAGE_KEY);
      if (stored) {
        const layout: DashboardLayout = JSON.parse(stored);
        this.panels = layout.panels || [];

        // Find highest zIndex to continue from
        if (this.panels.length > 0) {
          const maxZ = Math.max(...this.panels.map(p => p.zIndex));
          this.nextZIndex = maxZ + 1;
        }
      }
    } catch (error) {
      console.error('Failed to load dashboard layout:', error);
      this.panels = [];
    }
  }

  /**
   * Reset layout to default
   */
  resetLayout(): void {
    if (confirm('Are you sure you want to reset the dashboard to default layout? This will remove all custom panels.')) {
      this.panels = [];
      this.nextZIndex = 1000;
      this.createDefaultLayout();
    }
  }

  /**
   * Clear all panels
   */
  clearAll(): void {
    if (confirm('Are you sure you want to remove all panels?')) {
      this.panels = [];
      this.saveLayout();
    }
  }

  /**
   * Generate unique panel ID
   */
  private generatePanelId(): string {
    return `panel-${Date.now()}-${Math.random().toString(36).substr(2, 9)}`;
  }

  /**
   * Type guards for panel config
   */
  isCandlestickConfig(config: any): config is CandlestickConfig {
    return 'symbol' in config && 'exchange' in config && 'timeframe' in config;
  }

  isHeatmapConfig(config: any): config is HeatmapConfig {
    return 'symbol' in config && 'exchange' in config && 'sampleCount' in config;
  }

  isSpaghettiConfig(config: any): config is SpaghettiConfig {
    return 'topN' in config;
  }

  /**
   * Get typed config for panel
   */
  getCandlestickConfig(panel: PanelConfig): CandlestickConfig | null {
    return this.isCandlestickConfig(panel.config) ? panel.config : null;
  }

  getHeatmapConfig(panel: PanelConfig): HeatmapConfig | null {
    return this.isHeatmapConfig(panel.config) ? panel.config : null;
  }

  getSpaghettiConfig(panel: PanelConfig): SpaghettiConfig | null {
    return this.isSpaghettiConfig(panel.config) ? panel.config : null;
  }
}
