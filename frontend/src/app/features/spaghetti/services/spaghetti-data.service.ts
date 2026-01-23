import { Injectable } from '@angular/core';
import { Observable, firstValueFrom } from 'rxjs';
import { ApiService } from '../../../core/services/api.service';
import {
  AnchorPoint,
  SpaghettiChartData,
  CreateAnchorPointRequest,
  UpdateAnchorPointRequest,
  AnchorPointsResponse,
  SpaghettiChartOptions
} from '../models/spaghetti.models';

/**
 * Service for managing spaghetti chart data and anchor points
 */
@Injectable({
  providedIn: 'root'
})
export class SpaghettiDataService {
  constructor(private apiService: ApiService) {}

  /**
   * Get spaghetti chart data
   */
  async getSpaghettiChartData(options: SpaghettiChartOptions = {}): Promise<SpaghettiChartData | null> {
    const { anchorPointId, topN = 200 } = options;

    try {
      const response = await firstValueFrom(
        this.apiService.getSpaghettiChart(anchorPointId, topN)
      );
      return response;
    } catch (error) {
      console.error('Failed to fetch spaghetti chart data:', error);
      return null;
    }
  }

  /**
   * Get all anchor points
   */
  async getAnchorPoints(): Promise<AnchorPoint[]> {
    try {
      const response: AnchorPointsResponse = await firstValueFrom(
        this.apiService.getAnchorPoints()
      );
      return response.anchorPoints || [];
    } catch (error) {
      console.error('Failed to fetch anchor points:', error);
      return [];
    }
  }

  /**
   * Create a new anchor point
   */
  async createAnchorPoint(request: CreateAnchorPointRequest): Promise<AnchorPoint | null> {
    try {
      const response = await firstValueFrom(
        this.apiService.createAnchorPoint(request.name, request.anchorTime, request.description)
      );
      return response;
    } catch (error) {
      console.error('Failed to create anchor point:', error);
      return null;
    }
  }

  /**
   * Update an existing anchor point
   */
  async updateAnchorPoint(
    id: string,
    request: UpdateAnchorPointRequest
  ): Promise<AnchorPoint | null> {
    try {
      const response = await firstValueFrom(
        this.apiService.updateAnchorPoint(id, request.name, request.anchorTime, request.description)
      );
      return response;
    } catch (error) {
      console.error('Failed to update anchor point:', error);
      return null;
    }
  }

  /**
   * Delete an anchor point
   */
  async deleteAnchorPoint(id: string): Promise<boolean> {
    try {
      await firstValueFrom(this.apiService.deleteAnchorPoint(id));
      return true;
    } catch (error) {
      console.error('Failed to delete anchor point:', error);
      return false;
    }
  }

  /**
   * Generate a color for a crypto line based on its index
   */
  generateLineColor(index: number, total: number): string {
    // Use HSL color space for better distribution
    const hue = (index / total) * 360;
    const saturation = 70 + (index % 3) * 10; // 70-90%
    const lightness = 45 + (index % 2) * 10; // 45-55%
    return `hsl(${hue}, ${saturation}%, ${lightness}%)`;
  }

  /**
   * Get color for top performers (green shades)
   */
  getTopPerformerColor(index: number): string {
    const greens = [
      '#00C853', // Bright green
      '#64DD17', // Light green
      '#76FF03', // Lime
      '#00E676', // Green accent
      '#69F0AE'  // Light green accent
    ];
    return greens[index % greens.length];
  }

  /**
   * Get color for bottom performers (red shades)
   */
  getBottomPerformerColor(index: number): string {
    const reds = [
      '#D32F2F', // Red
      '#F44336', // Light red
      '#E53935', // Red accent
      '#C62828', // Dark red
      '#FF1744'  // Red accent
    ];
    return reds[index % reds.length];
  }
}
