import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ArtistDto } from '../../shared/models/music.models';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly apiUrl = environment.apiUrl;

  constructor(private readonly http: HttpClient) {}

  searchArtist(name: string, fresh = false): Observable<ArtistDto> {
    let params = new HttpParams().set('name', name);
    if (fresh) {
      params = params.set('fresh', 'true');
    }

    return this.http.get<ArtistDto>(`${this.apiUrl}/artists/search`, { params });
  }

  getArtistByMbId(mbId: string, fresh = false): Observable<ArtistDto> {
    let params = new HttpParams();
    if (fresh) {
      params = params.set('fresh', 'true');
    }

    return this.http.get<ArtistDto>(`${this.apiUrl}/artists/${encodeURIComponent(mbId)}`, { params });
  }
}
