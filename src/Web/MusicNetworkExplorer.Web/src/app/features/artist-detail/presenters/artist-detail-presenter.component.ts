import { Component, EventEmitter, Output, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { DatePipe } from '@angular/common';
import { ArtistDto, BandDto } from '../../../shared/models/music.models';
import { SafeUrlPipe } from '../../../shared/pipes/safe-url.pipe';
import { LoadingSpinnerComponent } from '../../shared-features/loading-spinner.component';
import { BandListPresenterComponent } from './band-list-presenter.component';
import { MembershipTimelinePresenterComponent } from './membership-timeline-presenter.component';

@Component({
  selector: 'app-artist-detail-presenter',
  standalone: true,
  imports: [
    MatCardModule,
    MatIconModule,
    MatButtonModule,
    DatePipe,
    SafeUrlPipe,
    LoadingSpinnerComponent,
    BandListPresenterComponent,
    MembershipTimelinePresenterComponent,
  ],
  template: `
    <div class="mx-auto max-w-3xl px-4 py-6">
      <button mat-icon-button (click)="backClick.emit()" aria-label="Back to search">
        <mat-icon>arrow_back</mat-icon>
      </button>

      @if (artist(); as artist) {
        <mat-card class="mt-4">
          <div class="flex items-center gap-4 p-4">
            @if (artist.imageUrl) {
              <img
                [src]="artist.imageUrl | safeUrl"
                [alt]="artist.name"
                class="h-20 w-20 rounded-full object-cover"
              />
            } @else {
              <div class="flex h-20 w-20 items-center justify-center rounded-full bg-gray-200">
                <mat-icon class="!h-9 !w-9 !text-4xl text-gray-400">person</mat-icon>
              </div>
            }

            <div class="flex-1">
              <h1 class="text-2xl font-bold text-gray-800">{{ artist.name }}</h1>
              @if (artist.birthDate) {
                <p class="text-gray-500">Born: {{ artist.birthDate | date: 'MMM d, y' }}</p>
              }
            </div>

            <button mat-stroked-button color="primary" (click)="viewGraph.emit()">
              <mat-icon>hub</mat-icon>
              Network graph
            </button>
          </div>
        </mat-card>

        <mat-card class="mt-4">
          <h2 class="px-4 pt-4 text-lg font-semibold text-gray-700">Bands</h2>
          <app-band-list-presenter [bands]="artist.bands" (bandClick)="bandSelected.emit($event)" />
        </mat-card>

        <mat-card class="mt-4">
          <h2 class="px-4 pt-4 text-lg font-semibold text-gray-700">Membership Timeline</h2>
          <app-membership-timeline-presenter [bands]="artist.bands" />
        </mat-card>
      } @else if (loading()) {
        <app-loading-spinner message="Loading artist..." />
      } @else if (error()) {
        <mat-card class="mt-4 border-l-4 border-red-500">
          <p class="p-4 text-red-600">{{ error() }}</p>
        </mat-card>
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
}
