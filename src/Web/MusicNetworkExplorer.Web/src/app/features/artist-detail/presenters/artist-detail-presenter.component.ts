import { Component, EventEmitter, Output, effect, input, signal } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { DatePipe } from '@angular/common';
import { ArtistDto, BandDto } from '../../../shared/models/music.models';
import { SafeUrlPipe } from '../../../shared/pipes/safe-url.pipe';
import { LoadingSpinnerComponent } from '../../shared-features/loading-spinner.component';
import { GraphVisualizationPresenterComponent } from '../../graph/presenters/graph-visualization-presenter.component';
import { BandListPresenterComponent } from './band-list-presenter.component';
import { MembershipTimelinePresenterComponent } from './membership-timeline-presenter.component';

@Component({
  selector: 'app-artist-detail-presenter',
  standalone: true,
  imports: [
    MatIconModule,
    DatePipe,
    SafeUrlPipe,
    LoadingSpinnerComponent,
    GraphVisualizationPresenterComponent,
    BandListPresenterComponent,
    MembershipTimelinePresenterComponent,
  ],
  template: `
    <div class="mx-auto max-w-[1200px] px-6 py-8">
      <button
        class="btn-back"
        (click)="backClick.emit()"
        aria-label="Back to search"
      >
        <mat-icon>arrow_back</mat-icon>
        Back to search
      </button>

      @if (artist(); as artist) {
        <div class="card relative mb-7 flex flex-col items-center gap-7 overflow-hidden p-8 text-center md:flex-row md:items-start md:text-left">
          <div
            class="pointer-events-none absolute inset-y-0 right-0 w-2/5 bg-gradient-to-r from-transparent to-[rgba(124,92,255,0.06)]"
          ></div>

          @if (artist.imageUrl && !imageLoadFailed()) {
            <img
              [src]="artist.imageUrl | safeUrl"
              [alt]="artist.name"
              (error)="imageLoadFailed.set(true)"
              class="relative h-[140px] w-[140px] shrink-0 rounded-[20px] border-2 border-line object-cover shadow-[0_12px_40px_rgba(0,0,0,0.4)]"
            />
          } @else {
            <div
              class="relative flex h-[140px] w-[140px] shrink-0 items-center justify-center rounded-[20px] border-2 border-line bg-surface-elevated"
            >
              <mat-icon class="!h-16 !w-16 !text-6xl text-ink-muted">person</mat-icon>
            </div>
          }

          <div class="relative min-w-0 flex-1">
            <h1 class="mb-1.5 font-display text-[2rem] font-bold tracking-tight">{{ artist.name }}</h1>
            @if (artist.birthDate) {
              <p class="mb-5 text-ink-secondary">Born: {{ artist.birthDate | date: 'MMM d, y' }}</p>
            }

            <div class="flex flex-wrap justify-center gap-3 md:justify-start">
              <button class="btn-ghost" (click)="onShare()">
                {{ shareLabel() }}
              </button>
            </div>
          </div>
        </div>

        <div class="grid grid-cols-1 gap-6 lg:grid-cols-[1fr_1.4fr]">
          <div class="flex flex-col gap-6">
            <div class="card">
              <div class="border-b border-line px-[22px] py-[18px]">
                <h2 class="text-base font-semibold tracking-tight">Bands</h2>
              </div>
              <app-band-list-presenter [bands]="artist.bands" (bandClick)="bandSelected.emit($event)" />
            </div>

            <div class="card">
              <div class="border-b border-line px-[22px] py-[18px]">
                <h2 class="text-base font-semibold tracking-tight">Membership Timeline</h2>
              </div>
              <app-membership-timeline-presenter [bands]="artist.bands" />
            </div>
          </div>

          <div class="card flex min-h-[420px] flex-col">
            <div class="flex items-center justify-between border-b border-line px-[22px] py-[18px]">
              <h2 class="text-base font-semibold tracking-tight">{{ artist.name }}'s Network</h2>
              <button class="btn-ghost !px-3 !py-1.5 !text-xs" (click)="viewGraph.emit()">Expand</button>
            </div>
            <div class="relative flex-1 bg-surface-secondary">
              <app-graph-visualization-presenter [artist]="artist" />
            </div>
          </div>
        </div>
      } @else if (loading()) {
        <app-loading-spinner message="Loading artist..." />
      } @else if (error()) {
        <div class="card border-l-4 border-coral p-4">
          <p class="text-coral">{{ error() }}</p>
        </div>
      }
    </div>
  `,
})
export class ArtistDetailPresenterComponent {
  artist = input<ArtistDto | null>(null);
  loading = input(false);
  error = input<string | null>(null);

  @Output() bandSelected = new EventEmitter<BandDto>();
  @Output() backClick = new EventEmitter<void>();
  @Output() viewGraph = new EventEmitter<void>();

  protected readonly shareLabel = signal('Share');
  protected readonly imageLoadFailed = signal(false);

  constructor() {
    effect(
      () => {
        this.artist();
        this.imageLoadFailed.set(false);
      },
      { allowSignalWrites: true },
    );
  }

  async onShare(): Promise<void> {
    try {
      await navigator.clipboard.writeText(window.location.href);
      this.shareLabel.set('Copied!');
      setTimeout(() => this.shareLabel.set('Share'), 1500);
    } catch {
      // Clipboard access denied or unavailable; nothing to recover from here.
    }
  }
}
