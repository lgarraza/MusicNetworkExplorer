import { Component, DestroyRef, OnDestroy, OnInit, effect, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { switchMap } from 'rxjs';
import { MusicService } from '../../../core/services/music.service';
import { BandDto } from '../../../shared/models/music.models';
import { ArtistDetailPresenterComponent } from '../presenters/artist-detail-presenter.component';

const POLLING_INTERVAL = 2000;
const MAX_POLLING_ATTEMPTS = 10;

@Component({
  selector: 'app-artist-detail-container',
  standalone: true,
  imports: [ArtistDetailPresenterComponent],
  template: `
    <app-artist-detail-presenter
      [artist]="musicService.currentArtist()"
      [loading]="musicService.loading()"
      [error]="musicService.error()"
      (bandSelected)="onBandSelected($event)"
      (backClick)="onBack()"
      (viewGraph)="onViewGraph()"
    />
  `,
})
export class ArtistDetailContainerComponent implements OnInit, OnDestroy {
  private readonly destroyRef = inject(DestroyRef);

  private pollingHandle: ReturnType<typeof setInterval> | null = null;
  private pollingMbId: string | null = null;
  private pollingAttempts = 0;
  private readonly exhaustedMbIds = new Set<string>();

  constructor(
    private readonly route: ActivatedRoute,
    protected readonly musicService: MusicService,
    private readonly router: Router,
  ) {
    effect(() => {
      const artist = this.musicService.currentArtist();

      if (!artist || artist.imageUrl) {
        this.stopPolling();
        return;
      }

      if (this.exhaustedMbIds.has(artist.mbId)) {
        return;
      }

      this.startPolling(artist.mbId);
    });
  }

  ngOnInit(): void {
    this.route.paramMap
      .pipe(
        switchMap((params) => this.musicService.searchArtistByMbId(params.get('mbId')!)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  ngOnDestroy(): void {
    this.stopPolling();
  }

  private startPolling(mbId: string): void {
    if (this.pollingHandle && this.pollingMbId === mbId) {
      return;
    }

    this.stopPolling();
    this.pollingMbId = mbId;
    this.pollingAttempts = 0;

    console.log(`[image-poll] Artist image not cached yet for ${mbId}; polling every ${POLLING_INTERVAL}ms.`);

    this.pollingHandle = setInterval(() => {
      this.pollingAttempts++;
      console.log(`[image-poll] Checking for artist image (attempt ${this.pollingAttempts}/${MAX_POLLING_ATTEMPTS})...`);

      this.musicService.refreshArtist(mbId).catch((err) => {
        console.warn('[image-poll] Refresh failed, will retry on next tick', err);
      });

      if (this.pollingAttempts >= MAX_POLLING_ATTEMPTS) {
        console.log('[image-poll] Max polling attempts reached; giving up for this artist.');
        this.exhaustedMbIds.add(mbId);
        this.stopPolling();
      }
    }, POLLING_INTERVAL);
  }

  private stopPolling(): void {
    if (this.pollingHandle) {
      console.log('[image-poll] Stopping poll.');
      clearInterval(this.pollingHandle);
      this.pollingHandle = null;
      this.pollingMbId = null;
    }
  }

  onBandSelected(band: BandDto): void {
    this.musicService.selectBand(band);
    this.router.navigate(['/band', band.mbId]);
  }

  onBack(): void {
    this.router.navigate(['/']);
  }

  onViewGraph(): void {
    this.router.navigate(['/graph']);
  }
}
