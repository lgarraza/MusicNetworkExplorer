import { Component, EventEmitter, Output, computed, input } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { ArtistSearchResultDto, SearchArtistsResponse } from '../../../shared/models/music.models';
import { SafeUrlPipe } from '../../../shared/pipes/safe-url.pipe';
import { LoadingSpinnerComponent } from '../../shared-features/loading-spinner.component';

@Component({
  selector: 'app-search-results-presenter',
  standalone: true,
  imports: [DatePipe, MatCardModule, MatButtonModule, MatIconModule, SafeUrlPipe, LoadingSpinnerComponent],
  template: `
    <div class="mx-auto max-w-3xl px-4 py-6">
      <button mat-icon-button (click)="backClick.emit()" aria-label="Back to search">
        <mat-icon>arrow_back</mat-icon>
      </button>

      @if (response(); as response) {
        @if (response.totalCount === 0) {
          <mat-card class="mt-4">
            <p class="p-4 text-gray-500">No artists found for "{{ query() }}".</p>
          </mat-card>
        } @else {
          <h1 class="mt-4 text-xl font-semibold text-gray-800">Results for "{{ query() }}"</h1>
          <p class="text-gray-500">
            Showing {{ firstResultIndex() }}-{{ lastResultIndex() }} of {{ response.totalCount }} results
          </p>

          <div class="mt-4 flex flex-col gap-3">
            @for (artist of response.results; track artist.mbId) {
              <mat-card class="cursor-pointer hover:shadow-md" (click)="artistSelected.emit(artist)">
                <div class="flex items-center gap-4 p-4">
                  @if (artist.imageUrl) {
                    <img
                      [src]="artist.imageUrl | safeUrl"
                      [alt]="artist.name"
                      class="h-12 w-12 rounded-full object-cover"
                    />
                  } @else {
                    <div class="flex h-12 w-12 items-center justify-center rounded-full bg-gray-200">
                      <mat-icon class="!h-6 !w-6 !text-xl text-gray-400">person</mat-icon>
                    </div>
                  }

                  <div class="flex-1">
                    <div class="font-semibold text-gray-800">{{ artist.name }}</div>
                    @if (artist.birthDate) {
                      <div class="text-sm text-gray-500">Born: {{ artist.birthDate | date: 'MMM d, y' }}</div>
                    }
                  </div>

                  <div class="text-sm text-gray-500">
                    {{ artist.bandCount }} band{{ artist.bandCount === 1 ? '' : 's' }}
                  </div>
                  <mat-icon>chevron_right</mat-icon>
                </div>
              </mat-card>
            }
          </div>

          @if (response.totalPages > 1) {
            <div class="mt-6 flex items-center justify-center gap-4">
              <button mat-stroked-button [disabled]="response.page <= 1" (click)="pageChange.emit(response.page - 1)">
                <mat-icon>chevron_left</mat-icon>
                Prev
              </button>
              <span class="text-gray-600">Page {{ response.page }} of {{ response.totalPages }}</span>
              <button
                mat-stroked-button
                [disabled]="response.page >= response.totalPages"
                (click)="pageChange.emit(response.page + 1)"
              >
                Next
                <mat-icon>chevron_right</mat-icon>
              </button>
            </div>
          }
        }
      } @else if (loading()) {
        <app-loading-spinner message="Searching..." />
      } @else if (error()) {
        <mat-card class="mt-4 border-l-4 border-red-500">
          <p class="p-4 text-red-600">{{ error() }}</p>
        </mat-card>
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
