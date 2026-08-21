import { Injectable, computed, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ArtistDto, BandDto } from '../../shared/models/music.models';
import { ApiService } from './api.service';

@Injectable({ providedIn: 'root' })
export class MusicService {
  private readonly currentArtistSignal = signal<ArtistDto | null>(null);
  private readonly currentBandSignal = signal<BandDto | null>(null);
  private readonly loadingSignal = signal(false);
  private readonly errorSignal = signal<string | null>(null);

  readonly currentArtist = this.currentArtistSignal.asReadonly();
  readonly currentBand = this.currentBandSignal.asReadonly();
  readonly loading = this.loadingSignal.asReadonly();
  readonly error = this.errorSignal.asReadonly();

  readonly bandCount = computed(() => this.currentArtist()?.bands.length ?? 0);
  readonly isLoaded = computed(() => this.currentArtist() !== null);

  constructor(private readonly apiService: ApiService) {}

  async searchArtist(name: string, fresh = false): Promise<ArtistDto | null> {
    this.loadingSignal.set(true);
    this.errorSignal.set(null);

    try {
      const artist = await firstValueFrom(this.apiService.searchArtist(name, fresh));
      this.currentArtistSignal.set(artist);
      return artist;
    } catch {
      this.currentArtistSignal.set(null);
      this.errorSignal.set(`Artist "${name}" not found`);
      return null;
    } finally {
      this.loadingSignal.set(false);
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
