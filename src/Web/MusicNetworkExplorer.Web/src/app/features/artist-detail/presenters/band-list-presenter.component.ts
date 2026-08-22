import { Component, EventEmitter, Output, input, signal } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { DateRangePipe } from '../../../shared/pipes/date-range.pipe';
import { SafeUrlPipe } from '../../../shared/pipes/safe-url.pipe';
import { BandDto } from '../../../shared/models/music.models';

@Component({
  selector: 'app-band-list-presenter',
  standalone: true,
  imports: [MatIconModule, DateRangePipe, SafeUrlPipe],
  template: `
    <div class="flex flex-col gap-1 p-2">
      @for (band of bands(); track band.mbId) {
        <div class="connection-item" (click)="bandClick.emit(band)">
          @if (band.imageUrl && !failedImageIds().has(band.mbId)) {
            <img
              [src]="band.imageUrl | safeUrl"
              [alt]="band.name"
              (error)="onImageError(band.mbId)"
              class="h-12 w-12 shrink-0 rounded-xl border border-line object-cover"
            />
          } @else {
            <div class="grid h-12 w-12 shrink-0 place-items-center rounded-xl bg-surface-elevated text-ink-secondary">
              <mat-icon>groups</mat-icon>
            </div>
          }
          <div class="min-w-0 flex-1">
            <div class="text-[0.95rem] font-semibold text-ink-primary">{{ band.name }}</div>
            <div class="text-sm text-ink-muted">{{ band.founded | dateRange: band.dissolved }}</div>
          </div>
          <mat-icon class="text-ink-muted">chevron_right</mat-icon>
        </div>
      } @empty {
        <p class="px-4 py-6 text-ink-muted">No known band memberships yet.</p>
      }
    </div>
  `,
})
export class BandListPresenterComponent {
  bands = input<BandDto[]>([]);

  @Output() bandClick = new EventEmitter<BandDto>();

  protected readonly failedImageIds = signal(new Set<string>());

  onImageError(mbId: string): void {
    this.failedImageIds.update((ids) => new Set(ids).add(mbId));
  }
}
