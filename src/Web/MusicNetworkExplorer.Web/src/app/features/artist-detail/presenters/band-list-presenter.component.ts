import { Component, EventEmitter, Output, input } from '@angular/core';
import { MatListModule } from '@angular/material/list';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { DateRangePipe } from '../../../shared/pipes/date-range.pipe';
import { BandDto } from '../../../shared/models/music.models';

@Component({
  selector: 'app-band-list-presenter',
  standalone: true,
  imports: [MatListModule, MatIconModule, MatButtonModule, DateRangePipe],
  template: `
    <mat-list>
      @for (band of bands(); track band.mbId) {
        <mat-list-item>
          <span matListItemTitle>{{ band.name }}</span>
          <span matListItemLine>{{ band.founded | dateRange: band.dissolved }}</span>
          <button mat-icon-button matListItemMeta (click)="bandClick.emit(band)">
            <mat-icon>chevron_right</mat-icon>
          </button>
        </mat-list-item>
      } @empty {
        <p class="px-4 py-6 text-gray-500">No known band memberships yet.</p>
      }
    </mat-list>
  `,
})
export class BandListPresenterComponent {
  bands = input<BandDto[]>([]);

  @Output() bandClick = new EventEmitter<BandDto>();
}
