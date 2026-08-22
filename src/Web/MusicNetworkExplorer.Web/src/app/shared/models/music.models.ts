export interface BandDto {
  mbId: string;
  name: string;
  founded: string | null;
  dissolved: string | null;
  imageUrl: string | null;
  joinDate: string | null;
  leaveDate: string | null;
}

export interface ArtistDto {
  mbId: string;
  name: string;
  birthDate: string | null;
  imageUrl: string | null;
  fetchedAt: string;
  bands: BandDto[];
}

export interface ArtistSearchResultDto {
  mbId: string;
  name: string;
  birthDate: string | null;
  imageUrl: string | null;
  bandCount: number | null;
}

export interface SearchArtistsResponse {
  results: ArtistSearchResultDto[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}
