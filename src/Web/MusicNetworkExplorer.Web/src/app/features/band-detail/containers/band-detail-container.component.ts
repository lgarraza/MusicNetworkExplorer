import { Component, computed, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { map } from 'rxjs';
import { MusicService } from '../../../core/services/music.service';
import { BandDetailPresenterComponent } from '../presenters/band-detail-presenter.component';

@Component({
  selector: 'app-band-detail-container',
  standalone: true,
  imports: [BandDetailPresenterComponent],
  template: `
    <app-band-detail-presenter [band]="band()" [artistName]="artistName()" (backClick)="onBack()" />
  `,
})
export class BandDetailContainerComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly musicService = inject(MusicService);
  private readonly router = inject(Router);

  private readonly mbId = toSignal(this.route.params.pipe(map((params) => params['mbid'] as string)), {
    initialValue: '',
  });

  protected readonly band = computed(() => this.musicService.findBandByMbId(this.mbId()));
  protected readonly artistName = computed(() => this.musicService.currentArtist()?.name ?? null);

  onBack(): void {
    const artist = this.musicService.currentArtist();
    if (artist) {
      this.router.navigate(['/artist', artist.name]);
    } else {
      this.router.navigate(['/']);
    }
  }
}
