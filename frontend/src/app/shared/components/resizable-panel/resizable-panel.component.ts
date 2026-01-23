import { Component, Input, Output, EventEmitter, HostBinding } from '@angular/core';
import { CommonModule } from '@angular/common';
import { DragDropModule, CdkDragEnd } from '@angular/cdk/drag-drop';

export interface PanelPosition {
  x: number;
  y: number;
}

export interface PanelSize {
  width: number;
  height: number;
}

/**
 * Resizable and draggable panel component using Angular CDK
 * Used as a container for charts and other widgets
 */
@Component({
  selector: 'app-resizable-panel',
  standalone: true,
  imports: [CommonModule, DragDropModule],
  templateUrl: './resizable-panel.component.html',
  styleUrls: ['./resizable-panel.component.scss']
})
export class ResizablePanelComponent {
  @Input() title: string = 'Panel';
  @Input() width: number = 400;
  @Input() height: number = 300;
  @Input() minWidth: number = 200;
  @Input() minHeight: number = 150;
  @Input() resizable: boolean = true;
  @Input() draggable: boolean = true;
  @Input() closable: boolean = true;

  @Output() close = new EventEmitter<void>();
  @Output() positionChange = new EventEmitter<PanelPosition>();
  @Output() sizeChange = new EventEmitter<PanelSize>();

  isResizing: boolean = false;
  private resizeStartX: number = 0;
  private resizeStartY: number = 0;
  private startWidth: number = 0;
  private startHeight: number = 0;

  @HostBinding('style.width.px')
  get widthStyle(): number {
    return this.width;
  }

  @HostBinding('style.height.px')
  get heightStyle(): number {
    return this.height;
  }

  constructor() {}

  onDragEnded(event: CdkDragEnd): void {
    const element = event.source.element.nativeElement;
    const transform = element.style.transform;

    // Parse the translate values from the transform
    const regex = /translate3d\((-?\d+(?:\.\d+)?)px,\s*(-?\d+(?:\.\d+)?)px/;
    const match = transform.match(regex);

    if (match) {
      const x = parseFloat(match[1]);
      const y = parseFloat(match[2]);
      this.positionChange.emit({ x, y });
    }
  }

  onClose(): void {
    this.close.emit();
  }

  startResize(event: MouseEvent): void {
    if (!this.resizable) return;

    event.preventDefault();
    event.stopPropagation();

    this.isResizing = true;
    this.resizeStartX = event.clientX;
    this.resizeStartY = event.clientY;
    this.startWidth = this.width;
    this.startHeight = this.height;

    const mouseMoveHandler = (e: MouseEvent) => this.onResize(e);
    const mouseUpHandler = () => this.stopResize(mouseMoveHandler, mouseUpHandler);

    document.addEventListener('mousemove', mouseMoveHandler);
    document.addEventListener('mouseup', mouseUpHandler);
  }

  private onResize(event: MouseEvent): void {
    if (!this.isResizing) return;

    const deltaX = event.clientX - this.resizeStartX;
    const deltaY = event.clientY - this.resizeStartY;

    this.width = Math.max(this.minWidth, this.startWidth + deltaX);
    this.height = Math.max(this.minHeight, this.startHeight + deltaY);

    this.sizeChange.emit({ width: this.width, height: this.height });
  }

  private stopResize(
    mouseMoveHandler: (e: MouseEvent) => void,
    mouseUpHandler: () => void
  ): void {
    this.isResizing = false;
    document.removeEventListener('mousemove', mouseMoveHandler);
    document.removeEventListener('mouseup', mouseUpHandler);
  }
}
