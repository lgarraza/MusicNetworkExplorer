import { Injectable, computed, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ArtistDto, BandDto, SearchArtistsResponse } from '../../shared/models/music.models';
import { ApiService } from './api.service';

@Injectable({ providedIn: 'root' })
export class MusicService {
  private readonly currentArtistSignal = signal<ArtistDto | null>(null);
  private readonly currentBandSignal = signal<BandDto | null>(null);
  private readonly loadingSignal = signal(false);
  private readonly errorSignal = signal<string | null>(null);

  private readonly searchResultsSignal = signal<SearchArtistsResponse | null>(null);
  private readonly searchLoadingSignal = signal(false);
  private readonly searchErrorSignal = signal<string | null>(null);

  readonly currentArtist = this.currentArtistSignal.asReadonly();
  readonly currentBand = this.currentBandSignal.asReadonly();
  readonly loading = this.loadingSignal.asReadonly();
  readonly error = this.errorSignal.asReadonly();

  readonly searchResults = this.searchResultsSignal.asReadonly();
  readonly searchLoading = this.searchLoadingSignal.asReadonly();
  readonly searchError = this.searchErrorSignal.asReadonly();

  readonly bandCount = computed(() => this.currentArtist()?.bands.length ?? 0);
  readonly isLoaded = computed(() => this.currentArtist() !== null);

  constructor(private readonly apiService: ApiService) {}

  async searchArtists(query: string, page = 1, pageSize = 10): Promise<SearchArtistsResponse | null> {
    this.searchLoadingSignal.set(true);
    this.searchErrorSignal.set(null);

    try {
      const response = await firstValueFrom(this.apiService.searchArtists(query, page, pageSize));
      this.searchResultsSignal.set(response);
      return response;
    } catch {
      this.searchResultsSignal.set(null);
      this.searchErrorSignal.set(`Search failed for "${query}"`);
      return null;
    } finally {
      this.searchLoadingSignal.set(false);
    }
  }

  async searchArtistByMbId(mbId: string, fresh = false): Promise<ArtistDto | null> {
    this.loadingSignal.set(true);
    this.errorSignal.set(null);

    try {
      const artist = await firstValueFrom(this.apiService.getArtistByMbId(mbId, fresh));
      this.currentArtistSignal.set(artist);
      return artist;
    } catch {
      this.currentArtistSignal.set(null);
      this.errorSignal.set('Artist not found');
      return null;
    } finally {
      this.loadingSignal.set(false);
    }
  }

  async refreshArtist(mbId: string): Promise<ArtistDto | null> {
    try {
      const artist = await firstValueFrom(this.apiService.getArtistByMbId(mbId, false));
      this.currentArtistSignal.set(artist);
      return artist;
    } catch {
      return null;
    }
  }

  selectBand(band: BandDto): void {
    this.currentBandSignal.set(band);
  }

  findBandByMbId(mbId: string): BandDto | null {
    return this.currentArtist()?.bands.find((band) => band.mbId === mbId) ?? null;
  }

  clearArtist(): void {
    this.currentArtistSignal.set(null);
    this.currentBandSignal.set(null);
  }
}
