import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MusicService } from '../../../core/services/music.service';
import { GraphVisualizationPresenterComponent } from '../presenters/graph-visualization-presenter.component';

@Component({
  selector: 'app-graph-container',
  standalone: true,
  imports: [MatButtonModule, MatIconModule, GraphVisualizationPresenterComponent],
  template: `
    <div class="mx-auto max-w-4xl px-4 py-6">
      <button mat-icon-button (click)="router.navigate(['/'])" aria-label="Back">
        <mat-icon>arrow_back</mat-icon>
      </button>

      @if (musicService.currentArtist(); as artist) {
        <h1 class="mt-2 text-xl font-semibold text-gray-800">{{ artist.name }}'s network</h1>
        <app-graph-visualization-presenter [artist]="artist" />
      } @else {
        <p class="mt-4 text-gray-500">Search for an artist first to see their network graph.</p>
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
