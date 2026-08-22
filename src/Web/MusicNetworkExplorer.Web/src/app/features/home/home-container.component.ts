import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { MusicService } from '../../core/services/music.service';
import { slugify } from '../../shared/utils/slugify';
import { HomePresenterComponent } from './home-presenter.component';

@Component({
  selector: 'app-home-container',
  standalone: true,
  imports: [HomePresenterComponent],
  template: `
    <app-home-presenter
      [loading]="musicService.searchLoading()"
      [error]="musicService.searchError()"
      (search)="onSearch($event)"
    />
  `,
})
export class HomeContainerComponent {
  private readonly MIN_SEARCH_LENGTH = 3;

  constructor(
    protected readonly musicService: MusicService,
    private readonly router: Router,
  ) {}

  async onSearch(artistName: string): Promise<void> {
    const trimmedName = artistName.trim();
    if (trimmedName.length < this.MIN_SEARCH_LENGTH) {
      return;
    }

    this.musicService.clearArtist();

    const response = await this.musicService.searchArtists(trimmedName, 1, 10);
    if (!response || response.results.length === 0) {
      return;
    }

    const exactMatch = response.results.find((artist) => artist.name.toLowerCase() === trimmedName.toLowerCase());

    if (exactMatch) {
      await this.router.navigate(['/artist', slugify(exactMatch.name), exactMatch.mbId]);
    } else {
      await this.router.navigate(['/search-results', trimmedName]);
    }
  }
}
