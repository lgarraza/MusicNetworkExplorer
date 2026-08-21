import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { MusicService } from '../../core/services/music.service';
import { HomePresenterComponent } from './home-presenter.component';

@Component({
  selector: 'app-home-container',
  standalone: true,
  imports: [HomePresenterComponent],
  template: `
    <app-home-presenter
      [loading]="musicService.loading()"
      [error]="musicService.error()"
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

    // Limpiar estado anterior ANTES de buscar
    this.musicService.clearArtist();

    // Buscar artista
    const artist = await this.musicService.searchArtist(trimmedName);

    // Solo navegar si encontró
    if (artist) {
      const slug = artist.name
        .toLowerCase()
        .replace(/[^a-z0-9]+/g, '-')
        .replace(/^-+|-+$/g, '');

      await this.router.navigate(['/artist', slug, artist.mbId]);
    }
  }
}
