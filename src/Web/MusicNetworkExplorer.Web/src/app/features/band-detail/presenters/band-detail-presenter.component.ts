import { Component, EventEmitter, Output, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { DateRangePipe } from '../../../shared/pipes/date-range.pipe';
import { BandDto } from '../../../shared/models/music.models';

@Component({
  selector: 'app-band-detail-presenter',
  standalone: true,
  imports: [MatCardModule, MatIconModule, MatButtonModule, DateRangePipe],
  template: `
    <div class="mx-auto max-w-3xl px-4 py-6">
      <button mat-icon-button (click)="backClick.emit()" aria-label="Back">
        <mat-icon>arrow_back</mat-icon>
      </button>

      @if (band(); as band) {
        <mat-card class="mt-4">
          <div class="p-4">
            <h1 class="text-2xl font-bold text-gray-800">{{ band.name }}</h1>
            <p class="text-gray-500">Active: {{ band.founded | dateRange: band.dissolved }}</p>
            @if (artistName()) {
              <p class="mt-2 text-gray-600">
                {{ artistName() }}'s membership: {{ band.joinDate | dateRange: band.leaveDate }}
              </p>
            }
          </div>
        </mat-card>
      } @else {
        <mat-card class="mt-4">
          <p class="p-4 text-gray-500">
            No band details loaded. Search for an artist first, then select one of their bands.
          </p>
        </mat-card>
      }
    </div>
  `,
})
export class BandDetailPresenterComponent {
  band = input<BandDto | null>(null);
  artistName = input<string | null>(null);

  @Output() backClick = new EventEmitter<void>();
}
