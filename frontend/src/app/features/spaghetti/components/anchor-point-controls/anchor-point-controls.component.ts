import { Component, EventEmitter, Input, OnInit, Output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SpaghettiDataService } from '../../services/spaghetti-data.service';
import { AnchorPoint } from '../../models/spaghetti.models';

/**
 * Component for managing anchor points
 */
@Component({
  selector: 'app-anchor-point-controls',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './anchor-point-controls.component.html',
  styleUrls: ['./anchor-point-controls.component.scss']
})
export class AnchorPointControlsComponent implements OnInit {
  @Input() selectedAnchorPointId?: string;
  @Output() anchorPointChanged = new EventEmitter<string>();
  @Output() anchorPointsUpdated = new EventEmitter<void>();

  anchorPoints: AnchorPoint[] = [];
  isLoading = false;
  showCreateForm = false;
  showEditForm = false;
  editingAnchorPoint: AnchorPoint | null = null;

  // Create form
  newAnchorPointName = '';
  newAnchorPointDescription = '';
  newAnchorPointDate = '';
  newAnchorPointTime = '';

  // Edit form
  editAnchorPointName = '';
  editAnchorPointDescription = '';
  editAnchorPointDate = '';
  editAnchorPointTime = '';

  errorMessage: string | null = null;

  constructor(private spaghettiDataService: SpaghettiDataService) {}

  async ngOnInit(): Promise<void> {
    await this.loadAnchorPoints();
  }

  /**
   * Load all anchor points
   */
  async loadAnchorPoints(): Promise<void> {
    this.isLoading = true;
    this.errorMessage = null;

    try {
      this.anchorPoints = await this.spaghettiDataService.getAnchorPoints();

      // If no anchor point is selected and we have anchor points, select the first one
      if (!this.selectedAnchorPointId && this.anchorPoints.length > 0) {
        this.selectedAnchorPointId = this.anchorPoints[0].id;
        this.anchorPointChanged.emit(this.selectedAnchorPointId);
      }
    } catch (error) {
      console.error('Failed to load anchor points:', error);
      this.errorMessage = 'Failed to load anchor points';
    } finally {
      this.isLoading = false;
    }
  }

  /**
   * Handle anchor point selection change
   */
  onAnchorPointChange(anchorPointId: string): void {
    this.selectedAnchorPointId = anchorPointId;
    this.anchorPointChanged.emit(anchorPointId);
  }

  /**
   * Show create anchor point form
   */
  showCreate(): void {
    this.showCreateForm = true;
    this.showEditForm = false;

    // Set default to current date/time
    const now = new Date();
    this.newAnchorPointDate = now.toISOString().split('T')[0];
    this.newAnchorPointTime = now.toTimeString().split(' ')[0].substring(0, 5);
    this.newAnchorPointName = '';
    this.newAnchorPointDescription = '';
  }

  /**
   * Cancel create form
   */
  cancelCreate(): void {
    this.showCreateForm = false;
    this.newAnchorPointName = '';
    this.newAnchorPointDescription = '';
    this.errorMessage = null;
  }

  /**
   * Create new anchor point
   */
  async createAnchorPoint(): Promise<void> {
    if (!this.newAnchorPointName.trim()) {
      this.errorMessage = 'Please enter a name';
      return;
    }

    if (!this.newAnchorPointDate || !this.newAnchorPointTime) {
      this.errorMessage = 'Please select date and time';
      return;
    }

    this.isLoading = true;
    this.errorMessage = null;

    try {
      const anchorTime = new Date(`${this.newAnchorPointDate}T${this.newAnchorPointTime}`);

      const result = await this.spaghettiDataService.createAnchorPoint({
        name: this.newAnchorPointName.trim(),
        anchorTime,
        description: this.newAnchorPointDescription.trim() || undefined
      });

      if (result) {
        await this.loadAnchorPoints();
        this.selectedAnchorPointId = result.id;
        this.anchorPointChanged.emit(result.id);
        this.anchorPointsUpdated.emit();
        this.cancelCreate();
      } else {
        this.errorMessage = 'Failed to create anchor point';
      }
    } catch (error) {
      console.error('Failed to create anchor point:', error);
      this.errorMessage = 'Failed to create anchor point';
    } finally {
      this.isLoading = false;
    }
  }

  /**
   * Show edit anchor point form
   */
  showEdit(anchorPoint: AnchorPoint): void {
    this.editingAnchorPoint = anchorPoint;
    this.showEditForm = true;
    this.showCreateForm = false;

    // Parse existing anchor time
    const anchorTime = new Date(anchorPoint.anchorTime);
    this.editAnchorPointDate = anchorTime.toISOString().split('T')[0];
    this.editAnchorPointTime = anchorTime.toTimeString().split(' ')[0].substring(0, 5);
    this.editAnchorPointName = anchorPoint.name;
    this.editAnchorPointDescription = anchorPoint.description || '';
  }

  /**
   * Cancel edit form
   */
  cancelEdit(): void {
    this.showEditForm = false;
    this.editingAnchorPoint = null;
    this.errorMessage = null;
  }

  /**
   * Update anchor point
   */
  async updateAnchorPoint(): Promise<void> {
    if (!this.editingAnchorPoint) return;

    if (!this.editAnchorPointName.trim()) {
      this.errorMessage = 'Please enter a name';
      return;
    }

    if (!this.editAnchorPointDate || !this.editAnchorPointTime) {
      this.errorMessage = 'Please select date and time';
      return;
    }

    this.isLoading = true;
    this.errorMessage = null;

    try {
      const anchorTime = new Date(`${this.editAnchorPointDate}T${this.editAnchorPointTime}`);

      const result = await this.spaghettiDataService.updateAnchorPoint(
        this.editingAnchorPoint.id,
        {
          name: this.editAnchorPointName.trim(),
          anchorTime,
          description: this.editAnchorPointDescription.trim() || undefined
        }
      );

      if (result) {
        await this.loadAnchorPoints();
        this.anchorPointsUpdated.emit();
        this.cancelEdit();
      } else {
        this.errorMessage = 'Failed to update anchor point';
      }
    } catch (error) {
      console.error('Failed to update anchor point:', error);
      this.errorMessage = 'Failed to update anchor point';
    } finally {
      this.isLoading = false;
    }
  }

  /**
   * Delete anchor point
   */
  async deleteAnchorPoint(anchorPoint: AnchorPoint): Promise<void> {
    if (!confirm(`Are you sure you want to delete anchor point "${anchorPoint.name}"?`)) {
      return;
    }

    this.isLoading = true;
    this.errorMessage = null;

    try {
      const success = await this.spaghettiDataService.deleteAnchorPoint(anchorPoint.id);

      if (success) {
        await this.loadAnchorPoints();

        // If we deleted the selected anchor point, select another one
        if (this.selectedAnchorPointId === anchorPoint.id) {
          this.selectedAnchorPointId = this.anchorPoints.length > 0 ? this.anchorPoints[0].id : undefined;
          if (this.selectedAnchorPointId) {
            this.anchorPointChanged.emit(this.selectedAnchorPointId);
          }
        }

        this.anchorPointsUpdated.emit();
      } else {
        this.errorMessage = 'Failed to delete anchor point';
      }
    } catch (error) {
      console.error('Failed to delete anchor point:', error);
      this.errorMessage = 'Failed to delete anchor point';
    } finally {
      this.isLoading = false;
    }
  }

  /**
   * Format date for display
   */
  formatDate(dateString: string): string {
    const date = new Date(dateString);
    return date.toLocaleString();
  }

  /**
   * Get selected anchor point
   */
  getSelectedAnchorPoint(): AnchorPoint | undefined {
    return this.anchorPoints.find(ap => ap.id === this.selectedAnchorPointId);
  }
}
