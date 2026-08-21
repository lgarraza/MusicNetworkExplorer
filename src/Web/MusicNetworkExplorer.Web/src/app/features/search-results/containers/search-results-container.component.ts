import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { switchMap } from 'rxjs';
import { MusicService } from '../../../core/services/music.service';
import { ArtistSearchResultDto } from '../../../shared/models/music.models';
import { slugify } from '../../../shared/utils/slugify';
import { SearchResultsPresenterComponent } from '../presenters/search-results-presenter.component';

@Component({
  selector: 'app-search-results-container',
  standalone: true,
  imports: [SearchResultsPresenterComponent],
  template: `
    <app-search-results-presenter
      [query]="query()"
      [response]="musicService.searchResults()"
      [loading]="musicService.searchLoading()"
      [error]="musicService.searchError()"
      (artistSelected)="onArtistSelected($event)"
      (pageChange)="onPageChange($event)"
      (backClick)="onBack()"
    />
  `,
})
export class SearchResultsContainerComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  private readonly pageSize = 10;
  private currentPage = 1;

  protected readonly query = signal('');

  constructor(
    private readonly route: ActivatedRoute,
    protected readonly musicService: MusicService,
    private readonly router: Router,
  ) {}

  ngOnInit(): void {
    this.route.paramMap
      .pipe(
        switchMap((params) => {
          const q = params.get('query') ?? '';
          this.query.set(q);
          this.currentPage = 1;
          return this.musicService.searchArtists(q, this.currentPage, this.pageSize);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  onArtistSelected(artist: ArtistSearchResultDto): void {
    this.router.navigate(['/artist', slugify(artist.name), artist.mbId]);
  }

  onPageChange(page: number): void {
    this.currentPage = page;
    this.musicService.searchArtists(this.query(), page, this.pageSize);
  }

  onBack(): void {
    this.router.navigate(['/']);
  }
}
