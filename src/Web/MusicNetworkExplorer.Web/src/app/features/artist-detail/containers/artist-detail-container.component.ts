import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { switchMap } from 'rxjs';
import { MusicService } from '../../../core/services/music.service';
import { BandDto } from '../../../shared/models/music.models';
import { ArtistDetailPresenterComponent } from '../presenters/artist-detail-presenter.component';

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
export class ArtistDetailContainerComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);

  constructor(
    private readonly route: ActivatedRoute,
    protected readonly musicService: MusicService,
    private readonly router: Router,
  ) {}

  ngOnInit(): void {
    this.route.paramMap
      .pipe(
        switchMap((params) => this.musicService.searchArtistByMbId(params.get('mbId')!)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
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
