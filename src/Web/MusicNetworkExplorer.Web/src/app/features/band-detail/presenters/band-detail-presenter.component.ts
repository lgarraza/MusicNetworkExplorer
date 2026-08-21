import { Component, EventEmitter, Output, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { DateRangePipe } from '../../../shared/pipes/date-range.pipe';
import { BandDto } from '../../../shared/models/music.models';

@Component({
  selector: 'app-band-detail-presenter',
  standalone: true,
  imports: [MatIconModule, DateRangePipe],
  template: `
    <div class="mx-auto max-w-3xl px-6 py-8">
      <button
        class="btn-back"
        (click)="backClick.emit()"
        aria-label="Back"
      >
        <mat-icon>arrow_back</mat-icon>
        Back
      </button>

      @if (band(); as band) {
        <div class="card p-6">
          <h1 class="mb-1.5 font-display text-2xl font-bold tracking-tight">{{ band.name }}</h1>
          <p class="text-ink-secondary">Active: {{ band.founded | dateRange: band.dissolved }}</p>
          @if (artistName()) {
            <p class="mt-3 text-ink-secondary">
              {{ artistName() }}'s membership: {{ band.joinDate | dateRange: band.leaveDate }}
            </p>
          }
        </div>
      } @else {
        <div class="card p-4">
          <p class="text-ink-muted">No band details loaded. Search for an artist first, then select one of their bands.</p>
        </div>
      }
    </div>
  `,
})
export class BandDetailPresenterComponent {
  band = input<BandDto | null>(null);
  artistName = input<string | null>(null);

  @Output() backClick = new EventEmitter<void>();
}
