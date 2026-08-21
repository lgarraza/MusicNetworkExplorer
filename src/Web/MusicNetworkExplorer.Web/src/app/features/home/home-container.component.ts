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
  constructor(
    protected readonly musicService: MusicService,
    private readonly router: Router,
  ) {}

  async onSearch(artistName: string): Promise<void> {
    const artist = await this.musicService.searchArtist(artistName);
    if (artist) {
      await this.router.navigate(['/artist', artistName]);
    }
  }
}
