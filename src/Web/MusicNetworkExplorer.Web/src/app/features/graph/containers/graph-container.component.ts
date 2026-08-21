import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { MatIconModule } from '@angular/material/icon';
import { MusicService } from '../../../core/services/music.service';
import { GraphVisualizationPresenterComponent } from '../presenters/graph-visualization-presenter.component';

@Component({
  selector: 'app-graph-container',
  standalone: true,
  imports: [MatIconModule, GraphVisualizationPresenterComponent],
  template: `
    <div class="mx-auto max-w-4xl px-6 py-8">
      <button
        class="btn-back"
        (click)="router.navigate(['/'])"
        aria-label="Back"
      >
        <mat-icon>arrow_back</mat-icon>
        Back
      </button>

      @if (musicService.currentArtist(); as artist) {
        <h1 class="mb-4 font-display text-xl font-semibold tracking-tight">{{ artist.name }}'s Network</h1>
        <div class="card min-h-[520px] overflow-hidden bg-surface-secondary">
          <app-graph-visualization-presenter [artist]="artist" />
        </div>
      } @else {
        <div class="card p-4">
          <p class="text-ink-muted">Search for an artist first to see their network graph.</p>
        </div>
      }
    </div>
  `,
})
export class GraphContainerComponent {
  constructor(
    protected readonly musicService: MusicService,
    protected readonly router: Router,
  ) {}
}
