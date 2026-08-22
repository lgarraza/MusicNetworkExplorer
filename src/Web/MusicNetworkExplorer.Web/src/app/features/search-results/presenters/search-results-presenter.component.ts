import { Component, EventEmitter, Output, computed, input } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MatIconModule } from '@angular/material/icon';
import { ArtistSearchResultDto, SearchArtistsResponse } from '../../../shared/models/music.models';
import { SafeUrlPipe } from '../../../shared/pipes/safe-url.pipe';
import { LoadingSpinnerComponent } from '../../shared-features/loading-spinner.component';

@Component({
  selector: 'app-search-results-presenter',
  standalone: true,
  imports: [DatePipe, MatIconModule, SafeUrlPipe, LoadingSpinnerComponent],
  template: `
    <div class="mx-auto max-w-3xl px-6 py-8">
      <button
        class="btn-back"
        (click)="backClick.emit()"
        aria-label="Back to search"
      >
        <mat-icon>arrow_back</mat-icon>
        Back to search
      </button>

      @if (response(); as response) {
        @if (response.totalCount === 0) {
          <div class="card p-4">
            <p class="text-ink-muted">No artists found for "{{ query() }}".</p>
          </div>
        } @else {
          <h1 class="mb-1 font-display text-xl font-semibold tracking-tight">Results for "{{ query() }}"</h1>
          <p class="mb-4 text-ink-secondary">
            Showing {{ firstResultIndex() }}-{{ lastResultIndex() }} of {{ response.totalCount }} results
          </p>

          <div class="flex flex-col gap-3">
            @for (artist of response.results; track artist.mbId) {
              <div class="card cursor-pointer p-4 transition-colors hover:border-line-hover" (click)="artistSelected.emit(artist)">
                <div class="flex items-center gap-4">
                  @if (artist.imageUrl) {
                    <img
                      [src]="artist.imageUrl | safeUrl"
                      [alt]="artist.name"
                      class="h-12 w-12 rounded-full object-cover"
                    />
                  } @else {
                    <div class="flex h-12 w-12 items-center justify-center rounded-full bg-surface-elevated">
                      <mat-icon class="!h-6 !w-6 !text-xl text-ink-muted">person</mat-icon>
                    </div>
                  }

                  <div class="flex-1">
                    <div class="font-semibold text-ink-primary">{{ artist.name }}</div>
                    @if (artist.birthDate) {
                      <div class="text-sm text-ink-muted">Born: {{ artist.birthDate | date: 'MMM d, y' }}</div>
                    }
                  </div>

                  <div class="text-sm text-ink-muted">
                    @if (artist.bandCount === null) {
                      Not yet indexed
                    } @else {
                      {{ artist.bandCount }} band{{ artist.bandCount === 1 ? '' : 's' }}
                    }
                  </div>
                  <mat-icon class="text-ink-muted">chevron_right</mat-icon>
                </div>
              </div>
            }
          </div>

          @if (response.totalPages > 1) {
            <div class="mt-6 flex items-center justify-center gap-4">
              <button class="btn-ghost" [disabled]="response.page <= 1" (click)="pageChange.emit(response.page - 1)">
                <mat-icon class="!text-base">chevron_left</mat-icon>
                Prev
              </button>
              <span class="text-ink-secondary">Page {{ response.page }} of {{ response.totalPages }}</span>
              <button
                class="btn-ghost"
                [disabled]="response.page >= response.totalPages"
                (click)="pageChange.emit(response.page + 1)"
              >
                Next
                <mat-icon class="!text-base">chevron_right</mat-icon>
              </button>
            </div>
          }
        }
      } @else if (loading()) {
        <app-loading-spinner message="Searching..." />
      } @else if (error()) {
        <div class="card border-l-4 border-coral p-4">
          <p class="text-coral">{{ error() }}</p>
        </div>
      }
    </div>
  `,
})
export class SearchResultsPresenterComponent {
  query = input('');
  response = input<SearchArtistsResponse | null>(null);
  loading = input(false);
  error = input<string | null>(null);

  @Output() artistSelected = new EventEmitter<ArtistSearchResultDto>();
  @Output() pageChange = new EventEmitter<number>();
  @Output() backClick = new EventEmitter<void>();

  protected readonly firstResultIndex = computed(() => {
    const response = this.response();
    if (!response || response.totalCount === 0) {
      return 0;
    }
    return (response.page - 1) * response.pageSize + 1;
  });

  protected readonly lastResultIndex = computed(() => {
    const response = this.response();
    if (!response) {
      return 0;
    }
    return Math.min(response.page * response.pageSize, response.totalCount);
  });
}
